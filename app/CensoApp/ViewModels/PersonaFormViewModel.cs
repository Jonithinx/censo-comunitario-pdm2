using System.Collections.ObjectModel;
using System.Text.RegularExpressions;
using CensoApp.Models;
using CensoApp.Services.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CensoApp.ViewModels;

public partial class PersonaFormViewModel : BaseViewModel, IQueryAttributable
{
    private static readonly Regex DniRegex = new(@"^\d{4}-\d{4}-\d{5}$", RegexOptions.Compiled);
    private static readonly Regex TelefonoRegex = new(@"^\d{4}-\d{4}$", RegexOptions.Compiled);

    private readonly ILocalDatabaseService _localDb;
    private readonly IApiService _apiService;
    private readonly ISessionService _sessionService;
    private readonly IMediaService _mediaService;
    private readonly ILocationService _locationService;
    private readonly INotificationService _notificationService;
    private readonly INavigationService _navigationService;
    private readonly IDialogService _dialogService;

    private Guid? _editingId;
    private PersonaLocal? _registroOriginal;

    [ObservableProperty]
    private string tituloPagina = "Nueva persona censada";

    [ObservableProperty]
    private string dni = string.Empty;

    [ObservableProperty]
    private string nombres = string.Empty;

    [ObservableProperty]
    private string apellidos = string.Empty;

    [ObservableProperty]
    private DateTime fechaNacimiento = DateTime.Today.AddYears(-25);

    [ObservableProperty]
    private DateTime fechaMaxima = DateTime.Today;

    [ObservableProperty]
    private DateTime fechaMinima = DateTime.Today.AddYears(-120);

    [ObservableProperty]
    private ObservableCollection<string> sexos = new() { "Femenino", "Masculino" };

    [ObservableProperty]
    private string sexoSeleccionado = "Femenino";

    [ObservableProperty]
    private string telefono = string.Empty;

    [ObservableProperty]
    private ObservableCollection<SectorLocal> sectores = new();

    [ObservableProperty]
    private SectorLocal? sectorSeleccionado;

    [ObservableProperty]
    private string direccion = string.Empty;

    [ObservableProperty]
    private string fotoBase64 = string.Empty;

    [ObservableProperty]
    private double? latitud;

    [ObservableProperty]
    private double? longitud;

    [ObservableProperty]
    private string estadoUbicacion = "Sin ubicación capturada";

    [ObservableProperty]
    private string advertenciaGps = string.Empty;

    public PersonaFormViewModel(
        ILocalDatabaseService localDb,
        IApiService apiService,
        ISessionService sessionService,
        IMediaService mediaService,
        ILocationService locationService,
        INotificationService notificationService,
        INavigationService navigationService,
        IDialogService dialogService,
        IConnectivityService connectivityService) : base(connectivityService)
    {
        _localDb = localDb;
        _apiService = apiService;
        _sessionService = sessionService;
        _mediaService = mediaService;
        _locationService = locationService;
        _notificationService = notificationService;
        _navigationService = navigationService;
        _dialogService = dialogService;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("PersonaId", out var valor) && Guid.TryParse(valor?.ToString(), out var id))
        {
            _editingId = id;
            TituloPagina = "Editar registro censal";
        }
        else
        {
            _editingId = null;
            TituloPagina = "Nueva persona censada";
        }
    }

    [RelayCommand]
    public async Task InicializarAsync()
    {
        await _localDb.InicializarAsync();
        var listaSectores = await _localDb.ObtenerSectoresAsync();
        Sectores = new ObservableCollection<SectorLocal>(listaSectores);

        if (_editingId.HasValue)
        {
            _registroOriginal = await _localDb.ObtenerPersonaPorIdAsync(_editingId.Value);
            if (_registroOriginal is not null)
            {
                Dni = _registroOriginal.Dni;
                Nombres = _registroOriginal.Nombres;
                Apellidos = _registroOriginal.Apellidos;
                if (DateOnly.TryParse(_registroOriginal.FechaNacimientoIso, out var fn))
                {
                    FechaNacimiento = fn.ToDateTime(TimeOnly.MinValue);
                }
                SexoSeleccionado = _registroOriginal.Sexo;
                Telefono = _registroOriginal.Telefono ?? string.Empty;
                SectorSeleccionado = Sectores.FirstOrDefault(s => s.Id == _registroOriginal.SectorId) ?? Sectores.FirstOrDefault();
                Direccion = _registroOriginal.Direccion;
                FotoBase64 = _registroOriginal.FotoBase64;
                Latitud = _registroOriginal.Latitud;
                Longitud = _registroOriginal.Longitud;
                EstadoUbicacion = Latitud.HasValue && Longitud.HasValue
                    ? $"Latitud {Latitud:F5}, Longitud {Longitud:F5}"
                    : "Sin ubicación capturada";
            }
        }
        else if (SectorSeleccionado is null && Sectores.Count > 0)
        {
            SectorSeleccionado = Sectores.First();
        }
    }

    [RelayCommand]
    private async Task TomarFotoAsync()
    {
        var base64 = await _mediaService.TomarFotoBase64Async();
        if (!string.IsNullOrWhiteSpace(base64))
        {
            FotoBase64 = base64;
            await _dialogService.MostrarToastAsync("Fotografía capturada y optimizada.");
        }
    }

    [RelayCommand]
    private async Task ElegirGaleriaAsync()
    {
        var base64 = await _mediaService.ElegirDeGaleriaBase64Async();
        if (!string.IsNullOrWhiteSpace(base64))
        {
            FotoBase64 = base64;
            await _dialogService.MostrarToastAsync("Fotografía seleccionada y optimizada.");
        }
    }

    [RelayCommand]
    private async Task CapturarUbicacionAsync()
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        AdvertenciaGps = string.Empty;
        try
        {
            var ubicacion = await _locationService.CapturarUbicacionAsync();
            if (ubicacion is null)
            {
                AdvertenciaGps = "No se pudo obtener la señal GPS. Puede guardar el registro sin coordenadas e intentarlo después.";
                await _dialogService.MostrarToastAsync("GPS no disponible, puede guardar sin ubicación.");
                return;
            }

            if (ubicacion.Latitud < 12.9 || ubicacion.Latitud > 16.6 || ubicacion.Longitud < -89.4 || ubicacion.Longitud > -83.1)
            {
                AdvertenciaGps = "La ubicación obtenida está fuera de Honduras. Verifique el GPS o guarde sin coordenadas.";
                return;
            }

            Latitud = ubicacion.Latitud;
            Longitud = ubicacion.Longitud;
            var precision = ubicacion.PrecisionMetros.HasValue
                ? $" con precisión de {Math.Round(ubicacion.PrecisionMetros.Value)} metros"
                : string.Empty;
            EstadoUbicacion = $"Latitud {Latitud:F5}, Longitud {Longitud:F5}{precision}";
            await _dialogService.MostrarToastAsync("Ubicación GPS capturada.");
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task GuardarAsync()
    {
        if (IsBusy)
        {
            return;
        }

        MensajeError = string.Empty;
        var errorValidacion = ValidarFormulario();
        if (!string.IsNullOrWhiteSpace(errorValidacion))
        {
            MensajeError = errorValidacion;
            await _dialogService.MostrarAlertaAsync("Verifique los datos", errorValidacion);
            return;
        }

        if (await _localDb.ExisteDniLocalAsync(Dni.Trim(), _editingId))
        {
            MensajeError = "Ya existe un registro local con ese número de DNI.";
            await _dialogService.MostrarAlertaAsync("DNI duplicado", MensajeError);
            return;
        }

        IsBusy = true;
        try
        {
            var usuario = await _sessionService.ObtenerUsuarioActualAsync();
            var fechaNac = DateOnly.FromDateTime(FechaNacimiento);
            var ahora = DateTime.UtcNow;
            var telefonoLimpio = string.IsNullOrWhiteSpace(Telefono) ? null : Telefono.Trim();

            if (_editingId.HasValue && _registroOriginal is not null)
            {
                var actualizado = new PersonaLocal
                {
                    Id = _registroOriginal.Id,
                    Dni = Dni.Trim(),
                    Nombres = Nombres.Trim(),
                    Apellidos = Apellidos.Trim(),
                    FechaNacimientoIso = fechaNac.ToString("yyyy-MM-dd"),
                    Sexo = SexoSeleccionado,
                    Telefono = telefonoLimpio,
                    SectorId = SectorSeleccionado!.Id,
                    SectorNombre = SectorSeleccionado.Nombre,
                    Direccion = Direccion.Trim(),
                    FotoBase64 = FotoBase64,
                    Latitud = Latitud,
                    Longitud = Longitud,
                    RegistradoPorId = _registroOriginal.RegistradoPorId,
                    RegistradoPorNombre = _registroOriginal.RegistradoPorNombre,
                    FechaRegistroUtc = _registroOriginal.FechaRegistroUtc,
                    FechaModificacionUtc = ahora,
                    Eliminado = false,
                    EstadoSync = _registroOriginal.EstadoSync == EstadoSync.PendienteCrear
                        ? EstadoSync.PendienteCrear
                        : EstadoSync.PendienteEditar
                };

                if (ConnectivityService.EstaConectado && _registroOriginal.EstadoSync != EstadoSync.PendienteCrear)
                {
                    var req = new ActualizarPersonaRequest(
                        actualizado.Dni,
                        actualizado.Nombres,
                        actualizado.Apellidos,
                        fechaNac,
                        actualizado.Sexo,
                        actualizado.Telefono,
                        actualizado.SectorId,
                        actualizado.Direccion,
                        actualizado.FotoBase64,
                        actualizado.Latitud,
                        actualizado.Longitud);

                    var resp = await _apiService.ActualizarPersonaAsync(actualizado.Id, req);
                    if (resp.Exitoso && resp.Data is not null)
                    {
                        actualizado.EstadoSync = EstadoSync.Sincronizado;
                        actualizado.FechaModificacionUtc = resp.Data.FechaModificacion;
                        await _localDb.GuardarPersonaAsync(actualizado);
                        await _dialogService.MostrarSnackbarAsync("Registro actualizado en el servidor.");
                        await _navigationService.VolverAsync();
                        return;
                    }

                    if (resp.StatusCode is 400 or 403 or 409 or 413)
                    {
                        MensajeError = resp.Error ?? "No se pudo actualizar el registro.";
                        await _dialogService.MostrarAlertaAsync("No se pudo actualizar", MensajeError);
                        return;
                    }
                }

                await _localDb.GuardarPersonaAsync(actualizado);
                await _notificationService.ActualizarRecordatorioPendientesAsync(await _localDb.ContarPendientesAsync());
                await _dialogService.MostrarSnackbarAsync("Cambios guardados en modo sin conexión.");
                await _navigationService.VolverAsync();
            }
            else
            {
                var nuevoId = Guid.NewGuid();
                var nuevo = new PersonaLocal
                {
                    Id = nuevoId,
                    Dni = Dni.Trim(),
                    Nombres = Nombres.Trim(),
                    Apellidos = Apellidos.Trim(),
                    FechaNacimientoIso = fechaNac.ToString("yyyy-MM-dd"),
                    Sexo = SexoSeleccionado,
                    Telefono = telefonoLimpio,
                    SectorId = SectorSeleccionado!.Id,
                    SectorNombre = SectorSeleccionado.Nombre,
                    Direccion = Direccion.Trim(),
                    FotoBase64 = FotoBase64,
                    Latitud = Latitud,
                    Longitud = Longitud,
                    RegistradoPorId = usuario?.Id ?? 0,
                    RegistradoPorNombre = usuario?.NombreCompleto ?? string.Empty,
                    FechaRegistroUtc = ahora,
                    FechaModificacionUtc = ahora,
                    Eliminado = false,
                    EstadoSync = EstadoSync.PendienteCrear
                };

                if (ConnectivityService.EstaConectado)
                {
                    var req = new CrearPersonaRequest(
                        nuevo.Id,
                        nuevo.Dni,
                        nuevo.Nombres,
                        nuevo.Apellidos,
                        fechaNac,
                        nuevo.Sexo,
                        nuevo.Telefono,
                        nuevo.SectorId,
                        nuevo.Direccion,
                        nuevo.FotoBase64,
                        nuevo.Latitud,
                        nuevo.Longitud);

                    var resp = await _apiService.CrearPersonaAsync(req);
                    if (resp.Exitoso && resp.Data is not null)
                    {
                        nuevo.EstadoSync = EstadoSync.Sincronizado;
                        nuevo.FechaRegistroUtc = resp.Data.FechaRegistro;
                        nuevo.FechaModificacionUtc = resp.Data.FechaModificacion;
                        await _localDb.GuardarPersonaAsync(nuevo);
                        await _dialogService.MostrarSnackbarAsync("Persona registrada y sincronizada.");
                        await _navigationService.VolverAsync();
                        return;
                    }

                    if (resp.StatusCode is 400 or 403 or 409 or 413)
                    {
                        MensajeError = resp.Error ?? "No se pudo guardar el registro.";
                        await _dialogService.MostrarAlertaAsync("No se pudo guardar", MensajeError);
                        return;
                    }
                }

                await _localDb.GuardarPersonaAsync(nuevo);
                await _notificationService.ActualizarRecordatorioPendientesAsync(await _localDb.ContarPendientesAsync());
                await _dialogService.MostrarSnackbarAsync("Registro guardado localmente pendiente de sincronizar.");
                await _navigationService.VolverAsync();
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    private string? ValidarFormulario()
    {
        if (string.IsNullOrWhiteSpace(Dni) || !DniRegex.IsMatch(Dni.Trim()))
        {
            return "El DNI es obligatorio y debe tener el formato 0000-0000-00000.";
        }

        if (string.IsNullOrWhiteSpace(Nombres) || Nombres.Trim().Length > 80)
        {
            return "Los nombres son obligatorios y admiten hasta 80 caracteres.";
        }

        if (string.IsNullOrWhiteSpace(Apellidos) || Apellidos.Trim().Length > 80)
        {
            return "Los apellidos son obligatorios y admiten hasta 80 caracteres.";
        }

        var fn = DateOnly.FromDateTime(FechaNacimiento);
        var hoy = DateOnly.FromDateTime(DateTime.Today);
        if (fn > hoy)
        {
            return "La fecha de nacimiento no puede ser futura.";
        }

        var edad = hoy.Year - fn.Year;
        if (fn > hoy.AddYears(-edad))
        {
            edad--;
        }
        if (edad < 0 || edad > 120)
        {
            return "La edad calculada debe estar entre 0 y 120 años.";
        }

        if (!string.IsNullOrWhiteSpace(Telefono) && !TelefonoRegex.IsMatch(Telefono.Trim()))
        {
            return "El teléfono opcional debe tener el formato 0000-0000.";
        }

        if (SectorSeleccionado is null || SectorSeleccionado.Id <= 0)
        {
            return "Debe seleccionar un sector.";
        }

        if (string.IsNullOrWhiteSpace(Direccion) || Direccion.Trim().Length > 200)
        {
            return "La dirección es obligatoria y admite hasta 200 caracteres.";
        }

        if (string.IsNullOrWhiteSpace(FotoBase64))
        {
            return "Debe capturar o seleccionar una fotografía.";
        }

        return null;
    }
}

