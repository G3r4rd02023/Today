using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Today.API.Autenticacion;
using Today.Application.Cobros;
using Today.Application.Cobros.ObtenerCobrosPendientes;
using Today.Application.Cobros.ObtenerResumenCobros;
using Today.Domain.Excepciones;

namespace Today.API.Controllers;

[ApiController]
[Route("api/cobros")]
[Authorize]
public sealed class CobrosController(
    ObtenerCobrosPendientesCasoDeUso obtenerCobrosPendientes,
    ObtenerResumenCobrosCasoDeUso obtenerResumenCobros) : ControllerBase
{
    [HttpGet("pendientes")]
    [ProducesResponseType<CobrosPendientesRespuesta>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CobrosPendientesRespuesta>> ObtenerPendientes(
        [FromQuery(Name = "orden")] string? orden,
        CancellationToken ct)
    {
        if (User.ObtenerUsuarioId() is not { } usuarioId)
        {
            return Unauthorized();
        }

        return Ok(await obtenerCobrosPendientes.EjecutarAsync(
            usuarioId,
            ParsearOrden(orden),
            ct));
    }

    [HttpGet("resumen")]
    [ProducesResponseType<ResumenCobrosRespuesta>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ResumenCobrosRespuesta>> ObtenerResumen(CancellationToken ct)
    {
        if (User.ObtenerUsuarioId() is not { } usuarioId)
        {
            return Unauthorized();
        }

        return Ok(await obtenerResumenCobros.EjecutarAsync(usuarioId, ct));
    }

    private static OrdenCobrosPendientes ParsearOrden(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor)
            || string.Equals(valor.Trim(), "antiguedad", StringComparison.OrdinalIgnoreCase))
        {
            return OrdenCobrosPendientes.Antiguedad;
        }

        if (string.Equals(valor.Trim(), "entrega", StringComparison.OrdinalIgnoreCase))
        {
            return OrdenCobrosPendientes.Entrega;
        }

        throw new DominioException("El orden debe ser antiguedad o entrega.");
    }
}
