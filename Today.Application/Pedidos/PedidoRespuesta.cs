using Today.Domain.Pedidos;

namespace Today.Application.Pedidos;

public sealed record PedidoRespuesta(
    Guid Id,
    string Cliente,
    string Telefono,
    decimal Monto,
    string Estado,
    DateOnly FechaEntrega,
    string? Notas,
    string Origen,
    DateTimeOffset CreadoEn)
{
    public static PedidoRespuesta Desde(Pedido pedido) =>
        new(
            pedido.Id,
            pedido.ClienteNombre,
            pedido.Telefono.Valor,
            pedido.Monto,
            pedido.Estado.ToString(),
            pedido.FechaEntrega,
            pedido.Notas,
            pedido.Origen.ToString(),
            pedido.CreadoEn);
}
