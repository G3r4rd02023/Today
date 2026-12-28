namespace Today.Domain.Pedidos;

/// <summary>
/// Cómo se creó el pedido: manualmente desde la app o por importación desde Excel/CSV.
/// </summary>
public enum OrigenPedido
{
    Manual,
    Excel,
}
