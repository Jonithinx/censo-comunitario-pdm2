using System.Collections.ObjectModel;
using CensoApp.Models;
using CensoApp.Services.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CensoApp.ViewModels;

public partial class PersonasListViewModel : BaseViewModel
{
    private readonly ILocalDatabaseService _localDb;
    private readonly ISyncService _syncService;
    private readonly ISessionService _sessionService;
    private readonly INavigationService _navigationService;
    private readonly IDialogService _dialogService;

    [ObservableProperty]
    private ObservableCollection<PersonaLocal> personas = new();

    [ObservableProperty]
    private ObservableCollection<SectorLocal> sectores = new();

    [ObservableProperty]
    private SectorLocal? sectorSeleccionado;

    [ObservableProperty]
    private string textoBusqueda = string.Empty;

    [ObservableProperty]
    private bool isRefreshing;

    [ObservableProperty]
    private int totalPendientes;

    [ObservableProperty]
    private bool tienePendientes;

    [ObservableProperty]
    private bool esAdministrador;

    [ObservableProperty]
    private string nombreUsuarioActual = string.Empty;

    [ObservableProperty]
    private string rolUsuarioActual = string.Empty;

    public PersonasListViewModel(
        ILocalDatabaseService localDb,
        ISyncService syncService,
        ISessionService sessionService,
        INavigationService navigationService,
        IDialogService dialogService,
        IConnectivityService connectivityService) : base(connectivityService)
    {
        _localDb = localDb;
        _syncService = syncService;
        _sessionService = sessionService;
        _navigationService = navigationService;
        _dialogService = dialogService;

        _syncService.SincronizacionCompletada += async (_, _) =>
        {
            await CargarListaLocalAsync();
        };
    }

    partial void OnSectorSeleccionadoChanged(SectorLocal? value)
    {
        _ = CargarListaLocalAsync();
    }

    partial void OnTextoBusquedaChanged(string value)
    {
        _ = CargarListaLocalAsync();
    }

    [RelayCommand]
    public async Task CargarAsync()
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        try
        {
            var usuario = await _sessionService.ObtenerUsuarioActualAsync();
            EsAdministrador = string.Equals(usuario?.Rol, "Administrador", StringComparison.OrdinalIgnoreCase);
            NombreUsuarioActual = usuario?.NombreCompleto ?? string.Empty;
            RolUsuarioActual = usuario?.Rol ?? string.Empty;

            await _localDb.InicializarAsync();
            await CargarSectoresAsync();
            await CargarListaLocalAsync();

            if (ConnectivityService.EstaConectado)
            {
                await _syncService.SincronizarAsync();
                await CargarSectoresAsync();
                await CargarListaLocalAsync();
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    public async Task RefrescarAsync()
    {
        IsRefreshing = true;
        try
        {
            if (ConnectivityService.EstaConectado)
            {
                var res = await _syncService.SincronizarAsync();
                await _dialogService.MostrarToastAsync(res.Mensaje);
            }
            else
            {
                await _dialogService.MostrarToastAsync("Sin conexión a internet. Mostrando datos locales.");
            }

            await CargarSectoresAsync();
            await CargarListaLocalAsync();
        }
        finally
        {
            IsRefreshing = false;
        }
    }

    [RelayCommand]
    public async Task CargarListaLocalAsync()
    {
        var sectorId = SectorSeleccionado is not null && SectorSeleccionado.Id > 0
            ? SectorSeleccionado.Id
            : (int?)null;

        var lista = await _localDb.ObtenerPersonasAsync(TextoBusqueda, sectorId);
        Personas = new ObservableCollection<PersonaLocal>(lista);

        TotalPendientes = await _localDb.ContarPendientesAsync();
        TienePendientes = TotalPendientes > 0;
    }

    [RelayCommand]
    public async Task IrADetalleAsync(PersonaLocal? persona)
    {
        if (persona is null)
        {
            return;
        }

        await _navigationService.IrAAsync("personaDetalle", new Dictionary<string, object>
        {
            ["PersonaId"] = persona.Id.ToString()
        });
    }

    [RelayCommand]
    public async Task IrACrearAsync()
    {
        await _navigationService.IrAAsync("personaForm");
    }

    [RelayCommand]
    public async Task IrAPendientesAsync()
    {
        await _navigationService.IrAAsync("pendientes");
    }

    [RelayCommand]
    public async Task IrAMapaAsync()
    {
        await _navigationService.IrAAsync("mapa");
    }

    [RelayCommand]
    public async Task IrAResumenAsync()
    {
        if (!EsAdministrador)
        {
            await _dialogService.MostrarAlertaAsync("Acceso restringido", "Solo un administrador puede consultar el resumen del censo.");
            return;
        }
        await _navigationService.IrAAsync("resumen");
    }

    [RelayCommand]
    public async Task CerrarSesionAsync()
    {
        var confirmar = await _dialogService.ConfirmarAsync(
            "Cerrar sesión",
            "Desea cerrar su sesión actual en la aplicación",
            "Cerrar sesión",
            "Cancelar");

        if (!confirmar)
        {
            return;
        }

        await _sessionService.CerrarSesionAsync();
        await _navigationService.IrAAsync("//login");
    }

    private async Task CargarSectoresAsync()
    {
        var guardados = await _localDb.ObtenerSectoresAsync();
        var lista = new List<SectorLocal> { new() { Id = 0, Nombre = "Todos los sectores" } };
        lista.AddRange(guardados);

        var seleccionadoId = SectorSeleccionado?.Id ?? 0;
        Sectores = new ObservableCollection<SectorLocal>(lista);
        SectorSeleccionado = Sectores.FirstOrDefault(s => s.Id == seleccionadoId) ?? Sectores.First();
    }
}

