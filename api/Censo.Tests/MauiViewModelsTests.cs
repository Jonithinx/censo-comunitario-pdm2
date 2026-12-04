using CensoApp.Models;
using CensoApp.Services.Interfaces;
using CensoApp.ViewModels;

namespace Censo.Tests;

public class MauiViewModelsTests
{
    [Fact]
    public async Task LoginViewModel_ConCredencialesValidas_GuardaSesionYNavegaAMain()
    {
        var api = new FakeAppApiService();
        var session = new FakeAppSessionService();
        var nav = new FakeAppNavigationService();
        var sync = new FakeAppSyncService();
        var dialog = new FakeAppDialogService();
        var conn = new FakeAppConnectivityService { EstaConectado = true };

        var vm = new LoginViewModel(api, session, nav, sync, dialog, conn)
        {
            NombreUsuario = "admin",
            Password = "Admin2026!",
            RecordarUsuario = true
        };

        await vm.IniciarSesionAsync();

        Assert.Equal("//main", nav.UltimaRuta);
        Assert.True(await session.TieneTokenVigenteAsync());
        Assert.Equal("admin", await session.ObtenerUsuarioRecordadoAsync());
    }

    [Fact]
    public async Task LoginViewModel_ConTokenVigente_SaltaAutomaticamenteAMain()
    {
        var api = new FakeAppApiService();
        var session = new FakeAppSessionService();
        await session.GuardarSesionAsync(
            new LoginResponse("token-valido", DateTime.UtcNow.AddHours(6), new UsuarioSesion(1, "Admin", "admin", "Administrador")),
            true);
        var nav = new FakeAppNavigationService();
        var sync = new FakeAppSyncService();
        var dialog = new FakeAppDialogService();
        var conn = new FakeAppConnectivityService { EstaConectado = true };

        var vm = new LoginViewModel(api, session, nav, sync, dialog, conn);

        await vm.InicializarAsync();

        Assert.Equal("//main", nav.UltimaRuta);
    }

    [Fact]
    public async Task PersonasListViewModel_CargarComoEncuestador_OcultaAccesoAResumenYCargaPersonas()
    {
        var db = new FakeAppLocalDatabaseService();
        await db.GuardarPersonaAsync(new PersonaLocal
        {
            Id = Guid.NewGuid(),
            Dni = "0501-1990-01001",
            Nombres = "Carlos",
            Apellidos = "Mejía",
            SectorId = 1,
            SectorNombre = "Central",
            EstadoSync = EstadoSync.PendienteCrear
        });

        var session = new FakeAppSessionService();
        await session.GuardarSesionAsync(
            new LoginResponse("token-enc", DateTime.UtcNow.AddHours(6), new UsuarioSesion(2, "María López", "encuestador1", "Encuestador")),
            false);

        var sync = new FakeAppSyncService();
        var nav = new FakeAppNavigationService();
        var dialog = new FakeAppDialogService();
        var conn = new FakeAppConnectivityService { EstaConectado = false };

        var vm = new PersonasListViewModel(db, sync, session, nav, dialog, conn);

        await vm.CargarAsync();

        Assert.False(vm.EsAdministrador);
        Assert.Single(vm.Personas);
        Assert.Equal(1, vm.TotalPendientes);
        Assert.True(vm.TienePendientes);
    }

    [Fact]
    public async Task PersonasListViewModel_FiltrarPorSector_MuestraSoloRegistrosDelSector()
    {
        var db = new FakeAppLocalDatabaseService();
        await db.GuardarPersonaAsync(new PersonaLocal
        {
            Id = Guid.NewGuid(),
            Dni = "0501-1990-01002",
            Nombres = "Ana",
            Apellidos = "Cruz",
            SectorId = 1,
            SectorNombre = "Central",
            EstadoSync = EstadoSync.Sincronizado
        });
        await db.GuardarPersonaAsync(new PersonaLocal
        {
            Id = Guid.NewGuid(),
            Dni = "0501-1991-01003",
            Nombres = "Luis",
            Apellidos = "Pineda",
            SectorId = 2,
            SectorNombre = "Norte",
            EstadoSync = EstadoSync.Sincronizado
        });

        var session = new FakeAppSessionService();
        await session.GuardarSesionAsync(
            new LoginResponse("token-adm", DateTime.UtcNow.AddHours(6), new UsuarioSesion(1, "Admin", "admin", "Administrador")),
            false);

        var vm = new PersonasListViewModel(
            db,
            new FakeAppSyncService(),
            session,
            new FakeAppNavigationService(),
            new FakeAppDialogService(),
            new FakeAppConnectivityService { EstaConectado = false });

        await vm.CargarAsync();
        vm.SectorSeleccionado = vm.Sectores.First(s => s.Id == 2);
        await vm.CargarListaLocalAsync();

        Assert.Single(vm.Personas);
        Assert.Equal("Luis Pineda", vm.Personas[0].NombreCompleto);
    }
}

internal class FakeAppApiService : IApiService
{
    public Task<ApiResult<LoginResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        if (request.NombreUsuario == "admin" && request.Password == "Admin2026!")
        {
            var login = new LoginResponse("jwt-fake", DateTime.UtcNow.AddHours(8), new UsuarioSesion(1, "Administrador General", "admin", "Administrador"));
            return Task.FromResult(ApiResult<LoginResponse>.Ok(login));
        }
        return Task.FromResult(ApiResult<LoginResponse>.Fail("Credenciales inválidas.", 401));
    }

    public Task<ApiResult<UsuarioSesion>> ObtenerPerfilAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(ApiResult<UsuarioSesion>.Fail("No implementado", 500));

    public Task<ApiResult<List<SectorApiDto>>> ObtenerSectoresAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(ApiResult<List<SectorApiDto>>.Ok(new List<SectorApiDto>()));

    public Task<ApiResult<PersonasPaginadasResponse>> ObtenerPersonasAsync(string? search, int? sectorId, int page, int pageSize, CancellationToken cancellationToken = default) =>
        Task.FromResult(ApiResult<PersonasPaginadasResponse>.Ok(new PersonasPaginadasResponse(new List<PersonaApiDto>(), 0, 1, 20, 0)));

    public Task<ApiResult<PersonaApiDto>> ObtenerPersonaPorIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(ApiResult<PersonaApiDto>.Fail("No encontrado", 404));

    public Task<ApiResult<PersonaApiDto>> CrearPersonaAsync(CrearPersonaRequest request, CancellationToken cancellationToken = default) =>
        Task.FromResult(ApiResult<PersonaApiDto>.Fail("No implementado", 500));

    public Task<ApiResult<PersonaApiDto>> ActualizarPersonaAsync(Guid id, ActualizarPersonaRequest request, CancellationToken cancellationToken = default) =>
        Task.FromResult(ApiResult<PersonaApiDto>.Fail("No implementado", 500));

    public Task<ApiResult<bool>> EliminarPersonaAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(ApiResult<bool>.Ok(true, 204));

    public Task<ApiResult<List<PersonaApiDto>>> ObtenerCambiosAsync(DateTime? desdeUtc, CancellationToken cancellationToken = default) =>
        Task.FromResult(ApiResult<List<PersonaApiDto>>.Ok(new List<PersonaApiDto>()));

    public Task<ApiResult<ResumenCensoResponse>> ObtenerResumenAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(ApiResult<ResumenCensoResponse>.Fail("No implementado", 500));
}

internal class FakeAppSessionService : ISessionService
{
    private LoginResponse? _login;
    private string? _recordado;

    public Task GuardarSesionAsync(LoginResponse login, bool recordarUsuario)
    {
        _login = login;
        _recordado = recordarUsuario ? login.Usuario.NombreUsuario : null;
        return Task.CompletedTask;
    }

    public Task<string?> ObtenerTokenAsync() => Task.FromResult(_login?.Token);
    public Task<bool> TieneTokenVigenteAsync() => Task.FromResult(_login is not null && _login.ExpiraEnUtc > DateTime.UtcNow);
    public Task<UsuarioSesion?> ObtenerUsuarioActualAsync() => Task.FromResult(_login?.Usuario);
    public Task<string?> ObtenerUsuarioRecordadoAsync() => Task.FromResult(_recordado);
    public Task CerrarSesionAsync()
    {
        _login = null;
        return Task.CompletedTask;
    }
}

internal class FakeAppNavigationService : INavigationService
{
    public string? UltimaRuta { get; private set; }

    public Task IrAAsync(string ruta, IDictionary<string, object>? parametros = null)
    {
        UltimaRuta = ruta;
        return Task.CompletedTask;
    }

    public Task VolverAsync()
    {
        UltimaRuta = "..";
        return Task.CompletedTask;
    }
}

internal class FakeAppSyncService : ISyncService
{
    public bool Sincronizando => false;
    public event EventHandler<SyncResultado>? SincronizacionCompletada;
    public void IniciarEscuchaRed() { }
    public Task<SyncResultado> SincronizarAsync(CancellationToken cancellationToken = default)
    {
        var res = new SyncResultado(0, 0, 0, "Sincronizado");
        SincronizacionCompletada?.Invoke(this, res);
        return Task.FromResult(res);
    }
}

internal class FakeAppDialogService : IDialogService
{
    public Task MostrarAlertaAsync(string titulo, string mensaje, string boton = "Aceptar") => Task.CompletedTask;
    public Task<bool> ConfirmarAsync(string titulo, string mensaje, string aceptar = "Sí", string cancelar = "Cancelar") => Task.FromResult(true);
    public Task MostrarToastAsync(string mensaje) => Task.CompletedTask;
    public Task MostrarSnackbarAsync(string mensaje) => Task.CompletedTask;
    public Task MostrarPermisoRechazadoAsync(string permisoNombre) => Task.CompletedTask;
    public Task AbrirMapaExternoAsync(double latitud, double longitud, string etiqueta) => Task.CompletedTask;
    public Task LlamarTelefonoAsync(string telefono) => Task.CompletedTask;
    public Task CompartirArchivoAsync(string rutaArchivo, string titulo) => Task.CompletedTask;
}

internal class FakeAppConnectivityService : IConnectivityService
{
    public bool EstaConectado { get; set; }
    public event EventHandler<bool>? ConectividadCambio;

    public void SimularCambio(bool conectado)
    {
        EstaConectado = conectado;
        ConectividadCambio?.Invoke(this, conectado);
    }
}

internal class FakeAppLocalDatabaseService : ILocalDatabaseService
{
    private readonly List<PersonaLocal> _personas = new();
    private readonly List<SectorLocal> _sectores = new()
    {
        new() { Id = 1, Nombre = "Central" },
        new() { Id = 2, Nombre = "Norte" },
        new() { Id = 3, Nombre = "Sur" }
    };

    public Task InicializarAsync() => Task.CompletedTask;
    public Task<List<SectorLocal>> ObtenerSectoresAsync() => Task.FromResult(_sectores.ToList());
    public Task GuardarSectoresAsync(IEnumerable<SectorLocal> sectores) => Task.CompletedTask;

    public Task<List<PersonaLocal>> ObtenerPersonasAsync(string? busqueda = null, int? sectorId = null)
    {
        var q = _personas.Where(p => !p.Eliminado && p.EstadoSync != EstadoSync.PendienteEliminar);
        if (sectorId.HasValue && sectorId.Value > 0)
        {
            q = q.Where(p => p.SectorId == sectorId.Value);
        }
        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            q = q.Where(p => p.NombreCompleto.Contains(busqueda, StringComparison.OrdinalIgnoreCase) || p.Dni.Contains(busqueda));
        }
        return Task.FromResult(q.ToList());
    }

    public Task<List<PersonaLocal>> ObtenerPersonasConUbicacionAsync(int? sectorId = null) =>
        Task.FromResult(_personas.Where(p => p.Latitud.HasValue && p.Longitud.HasValue).ToList());

    public Task<PersonaLocal?> ObtenerPersonaPorIdAsync(Guid id) =>
        Task.FromResult(_personas.FirstOrDefault(p => p.Id == id));

    public Task<bool> ExisteDniLocalAsync(string dni, Guid? excluirId = null) =>
        Task.FromResult(_personas.Any(p => p.Dni == dni && (!excluirId.HasValue || p.Id != excluirId.Value)));

    public Task GuardarPersonaAsync(PersonaLocal persona)
    {
        _personas.RemoveAll(p => p.Id == persona.Id);
        _personas.Add(persona);
        return Task.CompletedTask;
    }

    public Task GuardarPersonasDesdeServidorAsync(IEnumerable<PersonaApiDto> personas) => Task.CompletedTask;
    public Task EliminarFisicamenteAsync(Guid id)
    {
        _personas.RemoveAll(p => p.Id == id);
        return Task.CompletedTask;
    }

    public Task<List<PersonaLocal>> ObtenerPendientesAsync() =>
        Task.FromResult(_personas.Where(p => p.EstadoSync != EstadoSync.Sincronizado).ToList());

    public Task<int> ContarPendientesAsync() =>
        Task.FromResult(_personas.Count(p => p.EstadoSync != EstadoSync.Sincronizado));

    public Task<DateTime?> ObtenerUltimaSincronizacionUtcAsync() => Task.FromResult<DateTime?>(null);
    public Task GuardarUltimaSincronizacionUtcAsync(DateTime fechaUtc) => Task.CompletedTask;
}

