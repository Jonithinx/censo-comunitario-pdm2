using Censo.Domain.Enums;

namespace Censo.Application.DTOs;

public record CrearPersonaDto(
    Guid Id,
    string Dni,
    string Nombres,
    string Apellidos,
    DateOnly FechaNacimiento,
    Sexo Sexo,
    string? Telefono,
    int SectorId,
    string Direccion,
    string FotoBase64,
    double? Latitud,
    double? Longitud);

public record ActualizarPersonaDto(
    string Dni,
    string Nombres,
    string Apellidos,
    DateOnly FechaNacimiento,
    Sexo Sexo,
    string? Telefono,
    int SectorId,
    string Direccion,
    string FotoBase64,
    double? Latitud,
    double? Longitud);

public record PersonaDto(
    Guid Id,
    string Dni,
    string Nombres,
    string Apellidos,
    DateOnly FechaNacimiento,
    int Edad,
    Sexo Sexo,
    string? Telefono,
    int SectorId,
    string SectorNombre,
    string Direccion,
    string FotoBase64,
    double? Latitud,
    double? Longitud,
    int RegistradoPorId,
    string RegistradoPorNombre,
    DateTime FechaRegistro,
    DateTime FechaModificacion,
    bool Eliminado);

public record PersonasPaginadasDto(
    IReadOnlyList<PersonaDto> Items,
    int TotalRegistros,
    int Page,
    int PageSize,
    int TotalPaginas);

