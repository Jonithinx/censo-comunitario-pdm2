using System.Security.Claims;
using Censo.Application.DTOs;
using Censo.Application.Exceptions;
using Censo.Application.Services;
using Censo.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Censo.Api.Controllers;

[ApiController]
[Route("api/personas")]
[Authorize]
public class PersonasController : ControllerBase
{
    private readonly IPersonaService _personaService;

    public PersonasController(IPersonaService personaService)
    {
        _personaService = personaService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PersonasPaginadasDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<PersonasPaginadasDto>> Listar(
        [FromQuery] string? search,
        [FromQuery] int? sectorId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var resultado = await _personaService.ListarAsync(search, sectorId, page, pageSize, cancellationToken);
        return Ok(resultado);
    }

    [HttpGet("cambios")]
    [ProducesResponseType(typeof(IReadOnlyList<PersonaDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PersonaDto>>> Cambios(
        [FromQuery] DateTime? desde,
        CancellationToken cancellationToken = default)
    {
        var cambios = await _personaService.ObtenerCambiosAsync(desde, cancellationToken);
        return Ok(cambios);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(PersonaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PersonaDto>> ObtenerPorId(Guid id, CancellationToken cancellationToken = default)
    {
        var persona = await _personaService.ObtenerPorIdAsync(id, cancellationToken);
        return Ok(persona);
    }

    [HttpPost]
    [ProducesResponseType(typeof(PersonaDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status413PayloadTooLarge)]
    public async Task<ActionResult<PersonaDto>> Crear([FromBody] CrearPersonaDto dto, CancellationToken cancellationToken = default)
    {
        var usuarioId = ObtenerUsuarioId();
        var creada = await _personaService.CrearAsync(dto, usuarioId, cancellationToken);
        return CreatedAtAction(nameof(ObtenerPorId), new { id = creada.Id }, creada);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(PersonaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status413PayloadTooLarge)]
    public async Task<ActionResult<PersonaDto>> Actualizar(Guid id, [FromBody] ActualizarPersonaDto dto, CancellationToken cancellationToken = default)
    {
        var usuarioId = ObtenerUsuarioId();
        var rol = ObtenerRol();
        var actualizada = await _personaService.ActualizarAsync(id, dto, usuarioId, rol, cancellationToken);
        return Ok(actualizada);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Administrador")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Eliminar(Guid id, CancellationToken cancellationToken = default)
    {
        var rol = ObtenerRol();
        await _personaService.EliminarAsync(id, rol, cancellationToken);
        return NoContent();
    }

    private int ObtenerUsuarioId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(claim, out var id))
        {
            throw new UnauthorizedException("Token inválido o sin identificador de usuario.");
        }
        return id;
    }

    private RolUsuario ObtenerRol()
    {
        var claim = User.FindFirstValue(ClaimTypes.Role);
        if (!Enum.TryParse<RolUsuario>(claim, out var rol))
        {
            throw new UnauthorizedException("Token inválido o sin rol de usuario.");
        }
        return rol;
    }
}

