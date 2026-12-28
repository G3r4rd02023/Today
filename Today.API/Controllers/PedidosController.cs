using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Today.API.Autenticacion;
using Today.Application.Pedidos;
using Today.Application.Pedidos.ActualizarPedido;
using Today.Application.Pedidos.CambiarEstadoPedido;
using Today.Application.Pedidos.CrearPedido;
using Today.Application.Pedidos.EliminarPedido;
using Today.Application.Pedidos.ListarPedidos;
using Today.Application.Pedidos.ObtenerPedido;
using Today.Domain.Excepciones;

namespace Today.API.Controllers;

[ApiController]
[Route("api/pedidos")]
[Authorize]
public sealed class PedidosController(
    CrearPedidoCasoDeUso crearPedido,
    ObtenerPedidoCasoDeUso obtenerPedido,
    ListarPedidosCasoDeUso listarPedidos,
    ActualizarPedidoCasoDeUso actualizarPedido,
    CambiarEstadoPedidoCasoDeUso cambiarEstadoPedido,
    EliminarPedidoCasoDeUso eliminarPedido) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<ListaPedidosRespuesta>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ListaPedidosRespuesta>> Listar(
        [FromQuery(Name = "estado")] string? estado,
        [FromQuery(Name = "desde")] string? desde,
        [FromQuery(Name = "hasta")] string? hasta,
        [FromQuery(Name = "q")] string? q,
        [FromQuery(Name = "pagina")] string? pagina,
        [FromQuery(Name = "tamanoPagina")] string? tamanoPagina,
        CancellationToken ct)
    {
        if (User.ObtenerUsuarioId() is not { } usuarioId)
        {
            return Unauthorized();
        }

        var solicitud = new ListarPedidosSolicitud(
            estado,
            ParsearFecha(desde, "desde"),
            ParsearFecha(hasta, "hasta"),
            q,
            ParsearEntero(pagina, "La página"),
            ParsearEntero(tamanoPagina, "El tamaño de página"));

        return Ok(await listarPedidos.EjecutarAsync(usuarioId, solicitud, ct));
    }

    [HttpPost]
    [ProducesResponseType<PedidoRespuesta>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PedidoRespuesta>> Crear(
        [FromBody] CrearPedidoSolicitud solicitud,
        CancellationToken ct)
    {
        if (User.ObtenerUsuarioId() is not { } usuarioId)
        {
            return Unauthorized();
        }

        var pedido = await crearPedido.EjecutarAsync(usuarioId, solicitud, ct);
        return CreatedAtAction(nameof(ObtenerPorId), new { id = pedido.Id }, pedido);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<PedidoDetalleRespuesta>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PedidoDetalleRespuesta>> ObtenerPorId(Guid id, CancellationToken ct)
    {
        if (User.ObtenerUsuarioId() is not { } usuarioId)
        {
            return Unauthorized();
        }

        return Ok(await obtenerPedido.EjecutarAsync(usuarioId, id, ct));
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<PedidoRespuesta>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PedidoRespuesta>> Actualizar(
        Guid id,
        [FromBody] ActualizarPedidoSolicitud solicitud,
        CancellationToken ct)
    {
        if (User.ObtenerUsuarioId() is not { } usuarioId)
        {
            return Unauthorized();
        }

        return Ok(await actualizarPedido.EjecutarAsync(usuarioId, id, solicitud, ct));
    }

    [HttpPatch("{id:guid}/estado")]
    [ProducesResponseType<PedidoRespuesta>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PedidoRespuesta>> CambiarEstado(
        Guid id,
        [FromBody] CambiarEstadoPedidoSolicitud solicitud,
        CancellationToken ct)
    {
        if (User.ObtenerUsuarioId() is not { } usuarioId)
        {
            return Unauthorized();
        }

        return Ok(await cambiarEstadoPedido.EjecutarAsync(usuarioId, id, solicitud, ct));
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Eliminar(Guid id, CancellationToken ct)
    {
        if (User.ObtenerUsuarioId() is not { } usuarioId)
        {
            return Unauthorized();
        }

        await eliminarPedido.EjecutarAsync(usuarioId, id, ct);
        return NoContent();
    }

    private static DateOnly? ParsearFecha(string? valor, string nombre)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            return null;
        }

        if (DateOnly.TryParseExact(
                valor.Trim(),
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var fecha))
        {
            return fecha;
        }

        throw new DominioException($"La fecha '{nombre}' debe tener el formato AAAA-MM-DD.");
    }

    private static int? ParsearEntero(string? valor, string etiqueta)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            return null;
        }

        if (int.TryParse(valor.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var numero))
        {
            return numero;
        }

        throw new DominioException($"{etiqueta} debe ser un número entero.");
    }
}
