using Censo.Application.DTOs;
using Censo.Application.Exceptions;
using Censo.Application.Interfaces;
using Censo.Domain.Entities;
using Censo.Domain.Enums;
using Censo.Domain.Exceptions;

namespace Censo.Application.Services;

public interface IPersonaService
{
    Task<PersonasPaginadasDto> ListarAsync(string? search, int? sectorId, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<PersonaDto> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<PersonaDto> CrearAsync(CrearPersonaDto dto, int usuarioId, CancellationToken cancellationToken = default);
    Task<PersonaDto> ActualizarAsync(Guid id, ActualizarPersonaDto dto, int usuarioId, RolUsuario rol, CancellationToken cancellationToken = default);
    Task EliminarAsync(Guid id, RolUsuario rol, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PersonaDto>> ObtenerCambiosAsync(DateTime? desdeUtc, CancellationToken cancellationToken = default);
}

public class PersonaService : IPersonaService
{
    private readonly IPersonaRepository _personaRepository;
    private readonly ISectorRepository _sectorRepository;
    private readonly IUsuarioRepository _usuarioRepository;

    public PersonaService(
        IPersonaRepository personaRepository,
        ISectorRepository sectorRepository,
        IUsuarioRepository usuarioRepository)
    {
        _personaRepository = personaRepository;
        _sectorRepository = sectorRepository;
        _usuarioRepository = usuarioRepository;
    }

    public async Task<PersonasPaginadasDto> ListarAsync(string? search, int? sectorId, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var pagina = page < 1 ? 1 : page;
        var tamano = pageSize < 1 ? 20 : pageSize > 100 ? 100 : pageSize;

        var (items, total) = await _personaRepository.ObtenerPaginadoAsync(search, sectorId, pagina, tamano, cancellationToken);
        var dtos = items.Select(MapearADto).ToList();
        var totalPaginas = total == 0 ? 0 : (int)Math.Ceiling(total / (double)tamano);

        return new PersonasPaginadasDto(dtos, total, pagina, tamano, totalPaginas);
    }

    public async Task<PersonaDto> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var persona = await _personaRepository.ObtenerPorIdAsync(id, false, cancellationToken);
        if (persona is null)
        {
            throw new NotFoundException("La persona solicitada no existe.");
        }

        return MapearADto(persona);
    }

    public async Task<PersonaDto> CrearAsync(CrearPersonaDto dto, int usuarioId, CancellationToken cancellationToken = default)
    {
        var fotoNormalizada = FotoValidator.ValidarYNormalizar(dto.FotoBase64);

        var id = dto.Id == Guid.Empty ? Guid.NewGuid() : dto.Id;
        if (await _personaRepository.ExisteIdAsync(id, cancellationToken))
        {
            throw new ConflictException("Ya existe una persona registrada con ese identificador.");
        }

        var dniLimpio = dto.Dni?.Trim() ?? string.Empty;
        Persona.ValidarDni(dniLimpio);

        if (await _personaRepository.ExisteDniAsync(dniLimpio, null, cancellationToken))
        {
            throw new ConflictException("Ya existe una persona registrada con ese DNI.");
        }

        var sector = await _sectorRepository.ObtenerPorIdAsync(dto.SectorId, cancellationToken);
        if (sector is null)
        {
            throw new DomainValidationException("El sector seleccionado no existe.");
        }

        var usuario = await _usuarioRepository.ObtenerPorIdAsync(usuarioId, cancellationToken);
        if (usuario is null)
        {
            throw new UnauthorizedException("Usuario autenticado no válido.");
        }

        var ahora = DateTime.UtcNow;
        var persona = new Persona
        {
            Id = id,
            Dni = dniLimpio,
            Nombres = dto.Nombres?.Trim() ?? string.Empty,
            Apellidos = dto.Apellidos?.Trim() ?? string.Empty,
            FechaNacimiento = dto.FechaNacimiento,
            Sexo = dto.Sexo,
            Telefono = string.IsNullOrWhiteSpace(dto.Telefono) ? null : dto.Telefono.Trim(),
            SectorId = dto.SectorId,
            Sector = sector,
            Direccion = dto.Direccion?.Trim() ?? string.Empty,
            FotoBase64 = fotoNormalizada,
            Latitud = dto.Latitud,
            Longitud = dto.Longitud,
            RegistradoPorId = usuarioId,
            RegistradoPor = usuario,
            FechaRegistro = ahora,
            FechaModificacion = ahora,
            Eliminado = false
        };

        persona.ValidarDatos();

        await _personaRepository.AgregarAsync(persona, cancellationToken);
        return MapearADto(persona);
    }

    public async Task<PersonaDto> ActualizarAsync(Guid id, ActualizarPersonaDto dto, int usuarioId, RolUsuario rol, CancellationToken cancellationToken = default)
    {
        var persona = await _personaRepository.ObtenerPorIdAsync(id, false, cancellationToken);
        if (persona is null)
        {
            throw new NotFoundException("La persona solicitada no existe.");
        }

        if (rol == RolUsuario.Encuestador && persona.RegistradoPorId != usuarioId)
        {
            throw new ForbiddenException("Un encuestador solo puede editar registros creados por sí mismo.");
        }

        var fotoNormalizada = FotoValidator.ValidarYNormalizar(dto.FotoBase64);

        var dniLimpio = dto.Dni?.Trim() ?? string.Empty;
        Persona.ValidarDni(dniLimpio);

        if (await _personaRepository.ExisteDniAsync(dniLimpio, id, cancellationToken))
        {
            throw new ConflictException("Ya existe otra persona registrada con ese DNI.");
        }

        var sector = await _sectorRepository.ObtenerPorIdAsync(dto.SectorId, cancellationToken);
        if (sector is null)
        {
            throw new DomainValidationException("El sector seleccionado no existe.");
        }

        persona.Dni = dniLimpio;
        persona.Nombres = dto.Nombres?.Trim() ?? string.Empty;
        persona.Apellidos = dto.Apellidos?.Trim() ?? string.Empty;
        persona.FechaNacimiento = dto.FechaNacimiento;
        persona.Sexo = dto.Sexo;
        persona.Telefono = string.IsNullOrWhiteSpace(dto.Telefono) ? null : dto.Telefono.Trim();
        persona.SectorId = dto.SectorId;
        persona.Sector = sector;
        persona.Direccion = dto.Direccion?.Trim() ?? string.Empty;
        persona.FotoBase64 = fotoNormalizada;
        persona.Latitud = dto.Latitud;
        persona.Longitud = dto.Longitud;
        persona.FechaModificacion = DateTime.UtcNow;

        persona.ValidarDatos();

        await _personaRepository.ActualizarAsync(persona, cancellationToken);
        return MapearADto(persona);
    }

    public async Task EliminarAsync(Guid id, RolUsuario rol, CancellationToken cancellationToken = default)
    {
        if (rol != RolUsuario.Administrador)
        {
            throw new ForbiddenException("Solo un administrador puede eliminar registros.");
        }

        var persona = await _personaRepository.ObtenerPorIdAsync(id, false, cancellationToken);
        if (persona is null)
        {
            throw new NotFoundException("La persona solicitada no existe.");
        }

        persona.Eliminado = true;
        persona.FechaModificacion = DateTime.UtcNow;
        await _personaRepository.ActualizarAsync(persona, cancellationToken);
    }

    public async Task<IReadOnlyList<PersonaDto>> ObtenerCambiosAsync(DateTime? desdeUtc, CancellationToken cancellationToken = default)
    {
        var referencia = desdeUtc.HasValue
            ? DateTime.SpecifyKind(desdeUtc.Value.ToUniversalTime(), DateTimeKind.Utc)
            : DateTime.MinValue;

        var cambios = await _personaRepository.ObtenerCambiosDesdeAsync(referencia, cancellationToken);
        return cambios.Select(MapearADto).ToList();
    }

    private static PersonaDto MapearADto(Persona persona)
    {
        return new PersonaDto(
            persona.Id,
            persona.Dni,
            persona.Nombres,
            persona.Apellidos,
            persona.FechaNacimiento,
            persona.CalcularEdad(),
            persona.Sexo,
            persona.Telefono,
            persona.SectorId,
            persona.Sector?.Nombre ?? string.Empty,
            persona.Direccion,
            persona.FotoBase64,
            persona.Latitud,
            persona.Longitud,
            persona.RegistradoPorId,
            persona.RegistradoPor?.NombreCompleto ?? string.Empty,
            persona.FechaRegistro,
            persona.FechaModificacion,
            persona.Eliminado);
    }
}

