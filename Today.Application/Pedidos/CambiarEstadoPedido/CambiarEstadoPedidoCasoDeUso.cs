using Today.Application.Abstracciones;
using Today.Application.Tiendas;

namespace Today.Application.Pedidos.CambiarEstadoPedido;

public sealed record CambiarEstadoPedidoSolicitud(string Estado);

public sealed class CambiarEstadoPedidoCasoDeUso(
    ITiendaRepository tiendas,
    IPedidoRepository pedidos,
    IReloj reloj,
    IUnitOfWork unitOfWork)
{
    public async Task<PedidoRespuesta> EjecutarAsync(
        Guid usuarioId,
        Guid pedidoId,
        CambiarEstadoPedidoSolicitud solicitud,
        CancellationToken ct)
    {
        var tienda = await tiendas.ObtenerTiendaDeUsuarioAsync(usuarioId, ct);
        var pedido = await pedidos.ObtenerPedidoDeTiendaAsync(tienda.Id, pedidoId, ct);

        var estadoNuevo = EstadoPedidoParser.Parsear(solicitud.Estado);

        // Si el estado nuevo es el mismo, el dominio no cambia nada y no devuelve historial.
        var historial = pedido.CambiarEstado(estadoNuevo, reloj.Ahora);
        if (historial is null)
        {
            return PedidoRespuesta.Desde(pedido);
        }

        await pedidos.AgregarHistorialAsync(historial, ct);
        await unitOfWork.GuardarCambiosAsync(ct);

        return PedidoRespuesta.Desde(pedido);
    }
}
