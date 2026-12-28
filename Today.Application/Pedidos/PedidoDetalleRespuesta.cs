using Today.Domain.Pedidos;

namespace Today.Application.Pedidos;

public sealed record HistorialEstadoPedidoRespuesta(
    Guid Id,
    string EstadoAnterior,
    string EstadoNuevo,
    DateTimeOffset Fecha)
{
    public static HistorialEstadoPedidoRespuesta Desde(HistorialEstadoPedido historial) =>
        new(historial.Id, historial.EstadoAnterior.ToString(), historial.EstadoNuevo.ToString(), historial.Fecha);
}

public sealed record PedidoDetalleRespuesta(
    Guid Id,
    string Cliente,
    string Telefono,
    decimal Monto,
    string Estado,
    DateOnly FechaEntrega,
    string? Notas,
    string Origen,
    DateTimeOffset CreadoEn,
    IReadOnlyList<HistorialEstadoPedidoRespuesta> Historial)
{
    public static PedidoDetalleRespuesta Desde(Pedido pedido, IReadOnlyList<HistorialEstadoPedido> historial) =>
        new(
            pedido.Id,
            pedido.ClienteNombre,
            pedido.Telefono.Valor,
            pedido.Monto,
            pedido.Estado.ToString(),
            pedido.FechaEntrega,
            pedido.Notas,
            pedido.Origen.ToString(),
            pedido.CreadoEn,
            historial.Select(HistorialEstadoPedidoRespuesta.Desde).ToList());
}
