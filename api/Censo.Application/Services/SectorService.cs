using Censo.Application.DTOs;
using Censo.Application.Interfaces;

namespace Censo.Application.Services;

public interface ISectorService
{
    Task<IReadOnlyList<SectorDto>> ListarAsync(CancellationToken cancellationToken = default);
}

public class SectorService : ISectorService
{
    private readonly ISectorRepository _sectorRepository;

    public SectorService(ISectorRepository sectorRepository)
    {
        _sectorRepository = sectorRepository;
    }

    public async Task<IReadOnlyList<SectorDto>> ListarAsync(CancellationToken cancellationToken = default)
    {
        var sectores = await _sectorRepository.ObtenerTodosAsync(cancellationToken);
        return sectores.Select(s => new SectorDto(s.Id, s.Nombre)).ToList();
    }
}

