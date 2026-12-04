namespace Censo.Application.DTOs;

public record SectorDto(int Id, string Nombre);

public record ConteoCategoriaDto(string Categoria, int Cantidad);

public record ResumenCensoDto(
    int TotalPersonas,
    IReadOnlyList<ConteoCategoriaDto> PorSector,
    IReadOnlyList<ConteoCategoriaDto> PorSexo,
    IReadOnlyList<ConteoCategoriaDto> PorRangoEdad);

