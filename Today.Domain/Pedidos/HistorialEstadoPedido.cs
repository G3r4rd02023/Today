using Today.Domain.Excepciones;

namespace Today.Domain.Pedidos;

/// <summary>
/// Registro inmutable de un cambio de estado de un pedido.
/// La creación del pedido no genera una entrada de historial.
/// </summary>
public class HistorialEstadoPedido
{
    public Guid Id { get; private set; }
    public Guid PedidoId { get; private set; }
    public EstadoPedido EstadoAnterior { get; private set; }
    public EstadoPedido EstadoNuevo { get; private set; }
    public DateTimeOffset Fecha { get; private set; }

    private HistorialEstadoPedido()
    {
    }

    public static HistorialEstadoPedido Crear(
        Guid pedidoId,
        EstadoPedido estadoAnterior,
        EstadoPedido estadoNuevo,
        DateTimeOffset fecha)
    {
        if (pedidoId == Guid.Empty)
        {
            throw new DominioException("El historial debe pertenecer a un pedido.");
        }

        if (!Enum.IsDefined(estadoAnterior) || !Enum.IsDefined(estadoNuevo))
        {
            throw new DominioException("El estado del pedido no es válido.");
        }

        if (estadoAnterior == estadoNuevo)
        {
            throw new DominioException("El estado nuevo debe ser diferente al estado anterior.");
        }

        return new HistorialEstadoPedido
        {
            Id = Guid.NewGuid(),
            PedidoId = pedidoId,
            EstadoAnterior = estadoAnterior,
            EstadoNuevo = estadoNuevo,
            Fecha = fecha,
        };
    }
}
