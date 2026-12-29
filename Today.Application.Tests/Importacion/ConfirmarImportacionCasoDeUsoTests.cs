using Today.Application.Importacion;
using Today.Application.Importacion.ConfirmarImportacion;
using Today.Application.Tests.Pedidos;
using Today.Domain.Excepciones;
using Today.Domain.Pedidos;

namespace Today.Application.Tests.Importacion;

public class ConfirmarImportacionCasoDeUsoTests
{
    [Fact]
    public async Task Crea_todas_las_filas_con_origen_excel_en_una_transaccion()
    {
        var escenario = new EscenarioPedidos();
        var casoDeUso = new ConfirmarImportacionCasoDeUso(
            escenario.Tiendas,
            escenario.Pedidos,
            escenario.Reloj,
            escenario.UnitOfWork);
        var filas = new[]
        {
            new FilaPedidoImportacion(
                2,
                "Ana Pérez",
                "525512345678",
                100m,
                EstadoPedido.Pendiente,
                new DateOnly(2026, 12, 30)),
            new FilaPedidoImportacion(
                3,
                "Bruno Gómez",
                "15551234567",
                250.50m,
                EstadoPedido.Pagado,
                new DateOnly(2026, 12, 31)),
        };

        var respuesta = await casoDeUso.EjecutarAsync(
            EscenarioPedidos.UsuarioA,
            filas,
            CancellationToken.None);

        Assert.Equal(2, respuesta.Cantidad);
        Assert.Equal(2, escenario.Pedidos.Pedidos.Count);
        Assert.All(escenario.Pedidos.Pedidos, pedido =>
        {
            Assert.Equal(escenario.TiendaA.Id, pedido.TiendaId);
            Assert.Equal(OrigenPedido.Excel, pedido.Origen);
        });
        Assert.Equal(1, escenario.UnitOfWork.TransaccionCount);
        Assert.Equal(1, escenario.UnitOfWork.GuardadoCount);
    }

    [Fact]
    public async Task Sin_filas_no_abre_transaccion_ni_guarda()
    {
        var escenario = new EscenarioPedidos();
        var casoDeUso = new ConfirmarImportacionCasoDeUso(
            escenario.Tiendas,
            escenario.Pedidos,
            escenario.Reloj,
            escenario.UnitOfWork);

        await Assert.ThrowsAsync<DominioException>(() =>
            casoDeUso.EjecutarAsync(
                EscenarioPedidos.UsuarioA,
                [],
                CancellationToken.None));

        Assert.Empty(escenario.Pedidos.Pedidos);
        Assert.Equal(0, escenario.UnitOfWork.TransaccionCount);
        Assert.Equal(0, escenario.UnitOfWork.GuardadoCount);
    }
}
