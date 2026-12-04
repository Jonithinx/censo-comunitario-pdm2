using Censo.Application.DTOs;
using Censo.Application.Interfaces;
using Censo.Domain.Enums;

namespace Censo.Application.Services;

public interface IReporteService
{
    Task<ResumenCensoDto> ObtenerResumenAsync(CancellationToken cancellationToken = default);
}

public class ReporteService : IReporteService
{
    private readonly IPersonaRepository _personaRepository;
    private readonly ISectorRepository _sectorRepository;

    public ReporteService(IPersonaRepository personaRepository, ISectorRepository sectorRepository)
    {
        _personaRepository = personaRepository;
        _sectorRepository = sectorRepository;
    }

    public async Task<ResumenCensoDto> ObtenerResumenAsync(CancellationToken cancellationToken = default)
    {
        var personas = await _personaRepository.ObtenerTodasActivasAsync(cancellationToken);
        var sectores = await _sectorRepository.ObtenerTodosAsync(cancellationToken);

        var conteoPorSector = sectores
            .Select(sector => new ConteoCategoriaDto(
                sector.Nombre,
                personas.Count(p => p.SectorId == sector.Id)))
            .ToList();

        var conteoPorSexo = new List<ConteoCategoriaDto>
        {
            new(Sexo.Femenino.ToString(), personas.Count(p => p.Sexo == Sexo.Femenino)),
            new(Sexo.Masculino.ToString(), personas.Count(p => p.Sexo == Sexo.Masculino))
        };

        var edades = personas.Select(p => p.CalcularEdad()).ToList();
        var conteoPorRangoEdad = new List<ConteoCategoriaDto>
        {
            new("0 a 12 años", edades.Count(e => e <= 12)),
            new("13 a 17 años", edades.Count(e => e >= 13 && e <= 17)),
            new("18 a 35 años", edades.Count(e => e >= 18 && e <= 35)),
            new("36 a 59 años", edades.Count(e => e >= 36 && e <= 59)),
            new("60 años o más", edades.Count(e => e >= 60))
        };

        return new ResumenCensoDto(
            personas.Count,
            conteoPorSector,
            conteoPorSexo,
            conteoPorRangoEdad);
    }
}

