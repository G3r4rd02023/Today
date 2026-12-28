using Today.Domain.Pedidos;

namespace Today.Application.Abstracciones;

public interface IPedidoRepository
{
    /// <summary>
    /// Devuelve el pedido sólo si pertenece a la tienda, no está eliminado y existe;
    /// en cualquier otro caso devuelve <c>null</c>.
    /// </summary>
    Task<Pedido?> ObtenerPorIdAsync(Guid tiendaId, Guid pedidoId, CancellationToken ct);

    Task AgregarAsync(Pedido pedido, CancellationToken ct);

    Task AgregarHistorialAsync(HistorialEstadoPedido historial, CancellationToken ct);

    /// <summary>Historial de cambios de estado del pedido, ordenado por fecha ascendente.</summary>
    Task<IReadOnlyList<HistorialEstadoPedido>> ListarHistorialAsync(Guid pedidoId, CancellationToken ct);

    /// <summary>
    /// Lista pedidos no eliminados de la tienda que cumplen los filtros, ordenados por
    /// <c>CreadoEn</c> descendente (y luego por <c>Id</c>), junto con el total de coincidencias.
    /// <paramref name="pagina"/> es 1-based y <paramref name="tamanoPagina"/> mayor que cero.
    /// </summary>
    Task<(IReadOnlyList<Pedido> Pedidos, int Total)> ListarAsync(
        Guid tiendaId,
        FiltrosPedido filtros,
        int pagina,
        int tamanoPagina,
        CancellationToken ct);
}
