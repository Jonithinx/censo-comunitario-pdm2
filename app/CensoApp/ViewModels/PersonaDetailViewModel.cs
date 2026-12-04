using CensoApp.Models;
using CensoApp.Services.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CensoApp.ViewModels;

public partial class PersonaDetailViewModel : BaseViewModel, IQueryAttributable
{
    private readonly ILocalDatabaseService _localDb;
    private readonly IApiService _apiService;
    private readonly ISessionService _sessionService;
    private readonly INavigationService _navigationService;
    private readonly IDialogService _dialogService;
    private readonly INotificationService _notificationService;

    private Guid _personaId;

    [ObservableProperty]
    private PersonaLocal? persona;

    [ObservableProperty]
    private bool puedeEditar;

    [ObservableProperty]
    private bool puedeEliminar;

    [ObservableProperty]
    private string coordenadasTexto = "Sin ubicación registrada";

    public PersonaDetailViewModel(
        ILocalDatabaseService localDb,
        IApiService apiService,
        ISessionService sessionService,
        INavigationService navigationService,
        IDialogService dialogService,
        INotificationService notificationService,
        IConnectivityService connectivityService) : base(connectivityService)
    {
        _localDb = localDb;
        _apiService = apiService;
        _sessionService = sessionService;
        _navigationService = navigationService;
        _dialogService = dialogService;
        _notificationService = notificationService;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("PersonaId", out var valor) && Guid.TryParse(valor?.ToString(), out var id))
        {
            _personaId = id;
        }
    }

    [RelayCommand]
    public async Task CargarAsync()
    {
        if (_personaId == Guid.Empty)
        {
            return;
        }

        IsBusy = true;
        try
        {
            var local = await _localDb.ObtenerPersonaPorIdAsync(_personaId);
            if (local is null && ConnectivityService.EstaConectado)
            {
                var resp = await _apiService.ObtenerPersonaPorIdAsync(_personaId);
                if (resp.Exitoso && resp.Data is not null)
                {
                    await _localDb.GuardarPersonasDesdeServidorAsync(new[] { resp.Data });
                    local = await _localDb.ObtenerPersonaPorIdAsync(_personaId);
                }
            }

            Persona = local;
            if (Persona is null)
            {
                await _dialogService.MostrarAlertaAsync("No encontrado", "El registro solicitado ya no existe.");
                await _navigationService.VolverAsync();
                return;
            }

            CoordenadasTexto = Persona.TieneUbicacion
                ? $"Latitud {Persona.Latitud:F5}, Longitud {Persona.Longitud:F5}"
                : "Sin ubicación registrada";

            var usuario = await _sessionService.ObtenerUsuarioActualAsync();
            var esAdmin = string.Equals(usuario?.Rol, "Administrador", StringComparison.OrdinalIgnoreCase);
            PuedeEliminar = esAdmin;
            PuedeEditar = esAdmin || (usuario is not null && Persona.RegistradoPorId == usuario.Id);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task VerEnMapaAsync()
    {
        if (Persona is null || !Persona.TieneUbicacion)
        {
            await _dialogService.MostrarToastAsync("Este registro no tiene coordenadas guardadas.");
            return;
        }

        await _dialogService.AbrirMapaExternoAsync(Persona.Latitud!.Value, Persona.Longitud!.Value, Persona.NombreCompleto);
    }

    [RelayCommand]
    private async Task LlamarAsync()
    {
        if (Persona is null || !Persona.TieneTelefono)
        {
            return;
        }

        await _dialogService.LlamarTelefonoAsync(Persona.Telefono!);
    }

    [RelayCommand]
    private async Task EditarAsync()
    {
        if (Persona is null || !PuedeEditar)
        {
            await _dialogService.MostrarAlertaAsync("Sin permisos", "No tiene permisos para editar este registro.");
            return;
        }

        await _navigationService.IrAAsync("personaForm", new Dictionary<string, object>
        {
            ["PersonaId"] = Persona.Id.ToString()
        });
    }

    [RelayCommand]
    private async Task EliminarAsync()
    {
        if (Persona is null || !PuedeEliminar)
        {
            await _dialogService.MostrarAlertaAsync("Sin permisos", "Solo un administrador puede eliminar registros.");
            return;
        }

        var confirmar = await _dialogService.ConfirmarAsync(
            "Confirmar eliminación",
            $"Seguro que desea eliminar el registro de {Persona.NombreCompleto} con DNI {Persona.Dni}",
            "Eliminar",
            "Cancelar");

        if (!confirmar)
        {
            return;
        }

        IsBusy = true;
        try
        {
            if (Persona.EstadoSync == EstadoSync.PendienteCrear)
            {
                await _localDb.EliminarFisicamenteAsync(Persona.Id);
                await _notificationService.ActualizarRecordatorioPendientesAsync(await _localDb.ContarPendientesAsync());
                await _dialogService.MostrarSnackbarAsync("Registro local eliminado.");
                await _navigationService.VolverAsync();
                return;
            }

            if (ConnectivityService.EstaConectado)
            {
                var resp = await _apiService.EliminarPersonaAsync(Persona.Id);
                if (resp.Exitoso)
                {
                    await _localDb.EliminarFisicamenteAsync(Persona.Id);
                    await _dialogService.MostrarSnackbarAsync("Registro eliminado correctamente.");
                    await _navigationService.VolverAsync();
                    return;
                }

                if (resp.StatusCode == 403)
                {
                    await _dialogService.MostrarAlertaAsync("Sin permisos", resp.Error ?? "No tiene permisos para eliminar.");
                    return;
                }
            }

            Persona.EstadoSync = EstadoSync.PendienteEliminar;
            Persona.Eliminado = true;
            Persona.FechaModificacionUtc = DateTime.UtcNow;
            await _localDb.GuardarPersonaAsync(Persona);
            await _notificationService.ActualizarRecordatorioPendientesAsync(await _localDb.ContarPendientesAsync());
            await _dialogService.MostrarSnackbarAsync("Eliminación guardada pendiente de sincronización.");
            await _navigationService.VolverAsync();
        }
        finally
        {
            IsBusy = false;
        }
    }
}

