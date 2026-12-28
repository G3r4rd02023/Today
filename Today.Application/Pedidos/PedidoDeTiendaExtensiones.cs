using Today.Application.Abstracciones;
using Today.Application.Excepciones;
using Today.Domain.Pedidos;

namespace Today.Application.Pedidos;

internal static class PedidoDeTiendaExtensiones
{
    public static async Task<Pedido> ObtenerPedidoDeTiendaAsync(
        this IPedidoRepository pedidos,
        Guid tiendaId,
        Guid pedidoId,
        CancellationToken ct)
    {
        return await pedidos.ObtenerPorIdAsync(tiendaId, pedidoId, ct)
            ?? throw new NoEncontradoException("El pedido no existe.");
    }
}
