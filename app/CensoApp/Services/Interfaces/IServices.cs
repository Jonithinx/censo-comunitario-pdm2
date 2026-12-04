using CensoApp.Models;

namespace CensoApp.Services.Interfaces;

public interface ISessionService
{
    Task GuardarSesionAsync(LoginResponse login, bool recordarUsuario);
    Task<string?> ObtenerTokenAsync();
    Task<bool> TieneTokenVigenteAsync();
    Task<UsuarioSesion?> ObtenerUsuarioActualAsync();
    Task<string?> ObtenerUsuarioRecordadoAsync();
    Task CerrarSesionAsync();
}

public interface IApiService
{
    Task<ApiResult<LoginResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
    Task<ApiResult<UsuarioSesion>> ObtenerPerfilAsync(CancellationToken cancellationToken = default);
    Task<ApiResult<List<SectorApiDto>>> ObtenerSectoresAsync(CancellationToken cancellationToken = default);
    Task<ApiResult<PersonasPaginadasResponse>> ObtenerPersonasAsync(string? search, int? sectorId, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<ApiResult<PersonaApiDto>> ObtenerPersonaPorIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ApiResult<PersonaApiDto>> CrearPersonaAsync(CrearPersonaRequest request, CancellationToken cancellationToken = default);
    Task<ApiResult<PersonaApiDto>> ActualizarPersonaAsync(Guid id, ActualizarPersonaRequest request, CancellationToken cancellationToken = default);
    Task<ApiResult<bool>> EliminarPersonaAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ApiResult<List<PersonaApiDto>>> ObtenerCambiosAsync(DateTime? desdeUtc, CancellationToken cancellationToken = default);
    Task<ApiResult<ResumenCensoResponse>> ObtenerResumenAsync(CancellationToken cancellationToken = default);
}

public interface ILocalDatabaseService
{
    Task InicializarAsync();
    Task<List<SectorLocal>> ObtenerSectoresAsync();
    Task GuardarSectoresAsync(IEnumerable<SectorLocal> sectores);
    Task<List<PersonaLocal>> ObtenerPersonasAsync(string? busqueda = null, int? sectorId = null);
    Task<List<PersonaLocal>> ObtenerPersonasConUbicacionAsync(int? sectorId = null);
    Task<PersonaLocal?> ObtenerPersonaPorIdAsync(Guid id);
    Task<bool> ExisteDniLocalAsync(string dni, Guid? excluirId = null);
    Task GuardarPersonaAsync(PersonaLocal persona);
    Task GuardarPersonasDesdeServidorAsync(IEnumerable<PersonaApiDto> personas);
    Task EliminarFisicamenteAsync(Guid id);
    Task<List<PersonaLocal>> ObtenerPendientesAsync();
    Task<int> ContarPendientesAsync();
    Task<DateTime?> ObtenerUltimaSincronizacionUtcAsync();
    Task GuardarUltimaSincronizacionUtcAsync(DateTime fechaUtc);
}

public interface IConnectivityService
{
    bool EstaConectado { get; }
    event EventHandler<bool>? ConectividadCambio;
}

public interface ISyncService
{
    bool Sincronizando { get; }
    event EventHandler<SyncResultado>? SincronizacionCompletada;
    void IniciarEscuchaRed();
    Task<SyncResultado> SincronizarAsync(CancellationToken cancellationToken = default);
}

public interface IMediaService
{
    Task<string?> TomarFotoBase64Async();
    Task<string?> ElegirDeGaleriaBase64Async();
}

public interface ILocationService
{
    Task<UbicacionCaptura?> CapturarUbicacionAsync();
}

public interface INotificationService
{
    Task NotificarSincronizacionAsync(int enviados, int errores);
    Task ActualizarRecordatorioPendientesAsync(int cantidadPendientes);
}

public interface IDialogService
{
    Task MostrarAlertaAsync(string titulo, string mensaje, string boton = "Aceptar");
    Task<bool> ConfirmarAsync(string titulo, string mensaje, string aceptar = "Sí", string cancelar = "Cancelar");
    Task MostrarToastAsync(string mensaje);
    Task MostrarSnackbarAsync(string mensaje);
    Task MostrarPermisoRechazadoAsync(string permisoNombre);
    Task AbrirMapaExternoAsync(double latitud, double longitud, string etiqueta);
    Task LlamarTelefonoAsync(string telefono);
    Task CompartirArchivoAsync(string rutaArchivo, string titulo);
}

public interface INavigationService
{
    Task IrAAsync(string ruta, IDictionary<string, object>? parametros = null);
    Task VolverAsync();
}

