using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Today.API.Autenticacion;
using Today.Application.Tiendas;
using Today.Application.Tiendas.ActualizarTienda;
using Today.Application.Tiendas.CrearTienda;
using Today.Application.Tiendas.ObtenerTienda;

namespace Today.API.Controllers;

[ApiController]
[Route("api/tiendas")]
[Authorize]
public sealed class TiendasController(
    CrearTiendaCasoDeUso crearTienda,
    ObtenerTiendaCasoDeUso obtenerTienda,
    ActualizarTiendaCasoDeUso actualizarTienda) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<TiendaRespuesta>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TiendaRespuesta>> Crear(
        [FromBody] CrearTiendaSolicitud solicitud,
        CancellationToken ct)
    {
        if (User.ObtenerUsuarioId() is not { } usuarioId)
        {
            return Unauthorized();
        }

        var tienda = await crearTienda.EjecutarAsync(usuarioId, solicitud, ct);
        return StatusCode(StatusCodes.Status201Created, tienda);
    }

    [HttpGet("mia")]
    [ProducesResponseType<TiendaRespuesta>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TiendaRespuesta>> ObtenerMia(CancellationToken ct)
    {
        if (User.ObtenerUsuarioId() is not { } usuarioId)
        {
            return Unauthorized();
        }

        return Ok(await obtenerTienda.EjecutarAsync(usuarioId, ct));
    }

    [HttpPut("mia")]
    [ProducesResponseType<TiendaRespuesta>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TiendaRespuesta>> ActualizarMia(
        [FromBody] ActualizarTiendaSolicitud solicitud,
        CancellationToken ct)
    {
        if (User.ObtenerUsuarioId() is not { } usuarioId)
        {
            return Unauthorized();
        }

        return Ok(await actualizarTienda.EjecutarAsync(usuarioId, solicitud, ct));
    }
}
