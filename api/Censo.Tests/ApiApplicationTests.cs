using Censo.Application.DTOs;
using Censo.Application.Exceptions;
using Censo.Application.Interfaces;
using Censo.Application.Services;
using Censo.Domain.Entities;
using Censo.Domain.Enums;
using Censo.Domain.Exceptions;

namespace Censo.Tests;

public class ApiApplicationTests
{
    private const string FotoPngValida = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==";

    private static (PersonaService Service, FakePersonaRepository PersonaRepo, FakeSectorRepository SectorRepo, FakeUsuarioRepository UsuarioRepo) CrearContexto()
    {
        var personaRepo = new FakePersonaRepository();
        var sectorRepo = new FakeSectorRepository();
        var usuarioRepo = new FakeUsuarioRepository();
        var service = new PersonaService(personaRepo, sectorRepo, usuarioRepo);
        return (service, personaRepo, sectorRepo, usuarioRepo);
    }

    [Fact]
    public async Task CrearPersona_ConDatosValidos_CreaYCalculaEdadCorrectamente()
    {
        var (service, _, _, _) = CrearContexto();
        var fechaNac = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-30));
        var dto = new CrearPersonaDto(
            Guid.NewGuid(),
            "0501-1996-01234",
            "María",
            "Rodríguez",
            fechaNac,
            Sexo.Femenino,
            "9876-5432",
            1,
            "Bloque 2 casa 8, Rivera Hernández",
            FotoPngValida,
            15.5042,
            -88.0251);

        var resultado = await service.CrearAsync(dto, 1);

        Assert.Equal("0501-1996-01234", resultado.Dni);
        Assert.Equal(30, resultado.Edad);
        Assert.Equal("Central", resultado.SectorNombre);
    }

    [Fact]
    public async Task CrearPersona_ConDniDuplicado_LanzaConflictException()
    {
        var (service, _, _, _) = CrearContexto();
        var dto1 = new CrearPersonaDto(
            Guid.NewGuid(),
            "0501-1990-00001",
            "Juan",
            "Pérez",
            new DateOnly(1990, 4, 10),
            Sexo.Masculino,
            "9111-2222",
            1,
            "Calle principal 1",
            FotoPngValida,
            15.5042,
            -88.0251);

        await service.CrearAsync(dto1, 1);

        var dto2 = dto1 with { Id = Guid.NewGuid(), Nombres = "Otro" };

        await Assert.ThrowsAsync<ConflictException>(() => service.CrearAsync(dto2, 1));
    }

    [Fact]
    public async Task CrearPersona_ConFotoMayorAUnMegabyte_LanzaPayloadTooLargeException()
    {
        var (service, _, _, _) = CrearContexto();
        var bytesGrandes = new byte[1048577];
        bytesGrandes[0] = 0xFF;
        bytesGrandes[1] = 0xD8;
        bytesGrandes[2] = 0xFF;
        var base64Grande = Convert.ToBase64String(bytesGrandes);

        var dto = new CrearPersonaDto(
            Guid.NewGuid(),
            "0501-1992-00002",
            "Luis",
            "Gómez",
            new DateOnly(1992, 6, 15),
            Sexo.Masculino,
            null,
            2,
            "Pasaje norte 5",
            base64Grande,
            15.5100,
            -88.0200);

        await Assert.ThrowsAsync<PayloadTooLargeException>(() => service.CrearAsync(dto, 1));
    }

    [Fact]
    public async Task CrearPersona_ConCoordenadasFueraDeHonduras_LanzaDomainValidationException()
    {
        var (service, _, _, _) = CrearContexto();
        var dto = new CrearPersonaDto(
            Guid.NewGuid(),
            "0501-1988-00003",
            "Elena",
            "Castro",
            new DateOnly(1988, 2, 20),
            Sexo.Femenino,
            "9444-5555",
            3,
            "Calle sur 14",
            FotoPngValida,
            25.7617,
            -80.1918);

        await Assert.ThrowsAsync<DomainValidationException>(() => service.CrearAsync(dto, 1));
    }

    [Fact]
    public async Task ActualizarPersona_EncuestadorEnRegistroAjeno_LanzaForbiddenException()
    {
        var (service, _, _, _) = CrearContexto();
        var creada = await service.CrearAsync(new CrearPersonaDto(
            Guid.NewGuid(),
            "0501-1985-00004",
            "Pedro",
            "Sánchez",
            new DateOnly(1985, 8, 1),
            Sexo.Masculino,
            null,
            1,
            "Calle central 10",
            FotoPngValida,
            15.5042,
            -88.0251), 1);

        var actualizar = new ActualizarPersonaDto(
            creada.Dni,
            "Pedro Modificado",
            creada.Apellidos,
            creada.FechaNacimiento,
            creada.Sexo,
            creada.Telefono,
            creada.SectorId,
            creada.Direccion,
            FotoPngValida,
            creada.Latitud,
            creada.Longitud);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            service.ActualizarAsync(creada.Id, actualizar, 2, RolUsuario.Encuestador));
    }

    [Fact]
    public async Task EliminarPersona_ConRolEncuestador_LanzaForbiddenException()
    {
        var (service, _, _, _) = CrearContexto();
        var creada = await service.CrearAsync(new CrearPersonaDto(
            Guid.NewGuid(),
            "0501-1991-00005",
            "Rosa",
            "Méndez",
            new DateOnly(1991, 9, 12),
            Sexo.Femenino,
            null,
            4,
            "Bloque este 7",
            FotoPngValida,
            15.5042,
            -88.0251), 2);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            service.EliminarAsync(creada.Id, RolUsuario.Encuestador));
    }

    [Fact]
    public async Task EliminarPersona_ConRolAdministrador_MarcaBorradoLogico()
    {
        var (service, personaRepo, _, _) = CrearContexto();
        var creada = await service.CrearAsync(new CrearPersonaDto(
            Guid.NewGuid(),
            "0501-1993-00006",
            "Jorge",
            "Vásquez",
            new DateOnly(1993, 11, 3),
            Sexo.Masculino,
            null,
            5,
            "Bloque oeste 3",
            FotoPngValida,
            15.5042,
            -88.0251), 1);

        await service.EliminarAsync(creada.Id, RolUsuario.Administrador);

        var enRepo = await personaRepo.ObtenerPorIdAsync(creada.Id, true);
        Assert.NotNull(enRepo);
        Assert.True(enRepo!.Eliminado);
    }

    [Fact]
    public async Task ObtenerResumen_AgrupaPorSectorSexoYRangoDeEdad()
    {
        var (personaService, personaRepo, sectorRepo, _) = CrearContexto();
        await personaService.CrearAsync(new CrearPersonaDto(
            Guid.NewGuid(),
            "0501-2016-00007",
            "Sofía",
            "Díaz",
            DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-10)),
            Sexo.Femenino,
            null,
            1,
            "Central 1",
            FotoPngValida,
            15.5042,
            -88.0251), 1);

        await personaService.CrearAsync(new CrearPersonaDto(
            Guid.NewGuid(),
            "0501-1995-00008",
            "Marco",
            "Flores",
            DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-30)),
            Sexo.Masculino,
            null,
            2,
            "Norte 2",
            FotoPngValida,
            15.5042,
            -88.0251), 1);

        var reporteService = new ReporteService(personaRepo, sectorRepo);
        var resumen = await reporteService.ObtenerResumenAsync();

        Assert.Equal(2, resumen.TotalPersonas);
        Assert.Equal(1, resumen.PorSector.First(s => s.Categoria == "Central").Cantidad);
        Assert.Equal(1, resumen.PorSexo.First(s => s.Categoria == "Femenino").Cantidad);
        Assert.Equal(1, resumen.PorRangoEdad.First(r => r.Categoria == "0 a 12 años").Cantidad);
        Assert.Equal(1, resumen.PorRangoEdad.First(r => r.Categoria == "18 a 35 años").Cantidad);
    }

    [Fact]
    public async Task Login_ConCredencialesValidas_DevuelveTokenYUsuario()
    {
        var usuarioRepo = new FakeUsuarioRepository();
        var hasher = new FakePasswordHasher();
        var jwt = new FakeJwtTokenService();
        var authService = new AuthService(usuarioRepo, hasher, jwt);

        var respuesta = await authService.LoginAsync(new LoginRequestDto("admin", "Admin2026!"));

        Assert.Equal("token-jwt-prueba", respuesta.Token);
        Assert.Equal("Administrador", respuesta.Usuario.Rol);
    }
}

internal class FakePersonaRepository : IPersonaRepository
{
    private readonly List<Persona> _personas = new();

    public Task<(IReadOnlyList<Persona> Items, int Total)> ObtenerPaginadoAsync(string? search, int? sectorId, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var activas = _personas.Where(p => !p.Eliminado).ToList();
        return Task.FromResult<(IReadOnlyList<Persona>, int)>((activas, activas.Count));
    }

    public Task<Persona?> ObtenerPorIdAsync(Guid id, bool incluirEliminados = false, CancellationToken cancellationToken = default)
    {
        var persona = _personas.FirstOrDefault(p => p.Id == id && (incluirEliminados || !p.Eliminado));
        return Task.FromResult(persona);
    }

    public Task<bool> ExisteIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_personas.Any(p => p.Id == id));
    }

    public Task<bool> ExisteDniAsync(string dni, Guid? excluirId = null, CancellationToken cancellationToken = default)
    {
        var existe = _personas.Any(p => p.Dni == dni && (!excluirId.HasValue || p.Id != excluirId.Value));
        return Task.FromResult(existe);
    }

    public Task<IReadOnlyList<Persona>> ObtenerCambiosDesdeAsync(DateTime desdeUtc, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<Persona> cambios = _personas.Where(p => p.FechaModificacion >= desdeUtc).ToList();
        return Task.FromResult(cambios);
    }

    public Task<IReadOnlyList<Persona>> ObtenerTodasActivasAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<Persona> activas = _personas.Where(p => !p.Eliminado).ToList();
        return Task.FromResult(activas);
    }

    public Task AgregarAsync(Persona persona, CancellationToken cancellationToken = default)
    {
        _personas.Add(persona);
        return Task.CompletedTask;
    }

    public Task ActualizarAsync(Persona persona, CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }
}

internal class FakeSectorRepository : ISectorRepository
{
    private readonly List<Sector> _sectores = new()
    {
        new() { Id = 1, Nombre = "Central" },
        new() { Id = 2, Nombre = "Norte" },
        new() { Id = 3, Nombre = "Sur" },
        new() { Id = 4, Nombre = "Este" },
        new() { Id = 5, Nombre = "Oeste" },
        new() { Id = 6, Nombre = "Bordo" }
    };

    public Task<IReadOnlyList<Sector>> ObtenerTodosAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<Sector> lista = _sectores;
        return Task.FromResult(lista);
    }

    public Task<Sector?> ObtenerPorIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_sectores.FirstOrDefault(s => s.Id == id));
    }
}

internal class FakeUsuarioRepository : IUsuarioRepository
{
    private readonly List<Usuario> _usuarios = new()
    {
        new() { Id = 1, NombreCompleto = "Administrador General", NombreUsuario = "admin", PasswordHash = "Admin2026!", Rol = RolUsuario.Administrador },
        new() { Id = 2, NombreCompleto = "Encuestador Uno", NombreUsuario = "encuestador1", PasswordHash = "Censo2026!", Rol = RolUsuario.Encuestador }
    };

    public Task<Usuario?> ObtenerPorNombreUsuarioAsync(string nombreUsuario, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_usuarios.FirstOrDefault(u => u.NombreUsuario == nombreUsuario));
    }

    public Task<Usuario?> ObtenerPorIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_usuarios.FirstOrDefault(u => u.Id == id));
    }
}

internal class FakePasswordHasher : IPasswordHasher
{
    public string Hash(string password) => password;
    public bool Verify(string password, string hash) => password == hash;
}

internal class FakeJwtTokenService : IJwtTokenService
{
    public (string Token, DateTime ExpiraEnUtc) GenerarToken(Usuario usuario)
    {
        return ("token-jwt-prueba", DateTime.UtcNow.AddHours(8));
    }
}

