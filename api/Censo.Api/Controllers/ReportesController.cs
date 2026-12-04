using Censo.Application.DTOs;
using Censo.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Censo.Api.Controllers;

[ApiController]
[Route("api/reportes")]
[Authorize(Roles = "Administrador")]
public class ReportesController : ControllerBase
{
    private readonly IReporteService _reporteService;

    public ReportesController(IReporteService reporteService)
    {
        _reporteService = reporteService;
    }

    [HttpGet("resumen")]
    [ProducesResponseType(typeof(ResumenCensoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ResumenCensoDto>> Resumen(CancellationToken cancellationToken = default)
    {
        var resumen = await _reporteService.ObtenerResumenAsync(cancellationToken);
        return Ok(resumen);
    }
}

