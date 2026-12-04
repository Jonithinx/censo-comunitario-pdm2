using Censo.Application.DTOs;
using Censo.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Censo.Api.Controllers;

[ApiController]
[Route("api/sectores")]
[Authorize]
public class SectoresController : ControllerBase
{
    private readonly ISectorService _sectorService;

    public SectoresController(ISectorService sectorService)
    {
        _sectorService = sectorService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<SectorDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SectorDto>>> Listar(CancellationToken cancellationToken = default)
    {
        var sectores = await _sectorService.ListarAsync(cancellationToken);
        return Ok(sectores);
    }
}

