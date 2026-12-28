using Today.Application.Abstracciones;
using Today.Application.Tiendas;

namespace Today.Application.Pedidos.ObtenerPedido;

public sealed class ObtenerPedidoCasoDeUso(ITiendaRepository tiendas, IPedidoRepository pedidos)
{
    public async Task<PedidoDetalleRespuesta> EjecutarAsync(Guid usuarioId, Guid pedidoId, CancellationToken ct)
    {
        var tienda = await tiendas.ObtenerTiendaDeUsuarioAsync(usuarioId, ct);
        var pedido = await pedidos.ObtenerPedidoDeTiendaAsync(tienda.Id, pedidoId, ct);
        var historial = await pedidos.ListarHistorialAsync(pedido.Id, ct);

        return PedidoDetalleRespuesta.Desde(pedido, historial);
    }
}
