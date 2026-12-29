using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Today.API.Autenticacion;
using Today.Application.Panel.ObtenerResumenHoy;

namespace Today.API.Controllers;

[ApiController]
[Route("api/panel")]
[Authorize]
public sealed class PanelController(
    ObtenerResumenHoyCasoDeUso obtenerResumenHoy) : ControllerBase
{
    [HttpGet("hoy")]
    [ProducesResponseType<ResumenHoyRespuesta>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ResumenHoyRespuesta>> ObtenerHoy(CancellationToken ct)
    {
        if (User.ObtenerUsuarioId() is not { } usuarioId)
        {
            return Unauthorized();
        }

        return Ok(await obtenerResumenHoy.EjecutarAsync(usuarioId, ct));
    }
}
