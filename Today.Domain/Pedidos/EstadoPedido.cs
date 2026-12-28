namespace Today.Domain.Pedidos;

/// <summary>
/// Estados de un pedido. Las transiciones son libres entre los tres estados
/// y cada cambio se registra en <see cref="HistorialEstadoPedido"/>.
/// </summary>
public enum EstadoPedido
{
    Pendiente,
    Pagado,
    Entregado,
}
