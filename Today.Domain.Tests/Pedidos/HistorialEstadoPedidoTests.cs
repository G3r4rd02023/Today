using Today.Domain.Excepciones;
using Today.Domain.Pedidos;

namespace Today.Domain.Tests.Pedidos;

public class HistorialEstadoPedidoTests
{
    private static readonly Guid PedidoId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly DateTimeOffset Fecha = new(2026, 12, 29, 10, 30, 0, TimeSpan.Zero);

    [Fact]
    public void Crear_guarda_los_datos()
    {
        var historial = HistorialEstadoPedido.Crear(PedidoId, EstadoPedido.Pendiente, EstadoPedido.Pagado, Fecha);

        Assert.NotEqual(Guid.Empty, historial.Id);
        Assert.Equal(PedidoId, historial.PedidoId);
        Assert.Equal(EstadoPedido.Pendiente, historial.EstadoAnterior);
        Assert.Equal(EstadoPedido.Pagado, historial.EstadoNuevo);
        Assert.Equal(Fecha, historial.Fecha);
    }

    [Fact]
    public void Rechaza_un_pedido_vacio()
    {
        var excepcion = Assert.Throws<DominioException>(() =>
            HistorialEstadoPedido.Crear(Guid.Empty, EstadoPedido.Pendiente, EstadoPedido.Pagado, Fecha));

        Assert.Equal("El historial debe pertenecer a un pedido.", excepcion.Message);
    }

    [Theory]
    [InlineData((EstadoPedido)99, EstadoPedido.Pagado)]
    [InlineData(EstadoPedido.Pendiente, (EstadoPedido)99)]
    public void Rechaza_estados_fuera_del_enum(EstadoPedido estadoAnterior, EstadoPedido estadoNuevo)
    {
        var excepcion = Assert.Throws<DominioException>(() =>
            HistorialEstadoPedido.Crear(PedidoId, estadoAnterior, estadoNuevo, Fecha));

        Assert.Equal("El estado del pedido no es válido.", excepcion.Message);
    }

    [Fact]
    public void Rechaza_un_cambio_al_mismo_estado()
    {
        var excepcion = Assert.Throws<DominioException>(() =>
            HistorialEstadoPedido.Crear(PedidoId, EstadoPedido.Pagado, EstadoPedido.Pagado, Fecha));

        Assert.Equal("El estado nuevo debe ser diferente al estado anterior.", excepcion.Message);
    }
}
