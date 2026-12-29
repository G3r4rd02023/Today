using Today.Application.Cobros;
using Today.Application.Cobros.ObtenerCobrosPendientes;
using Today.Application.Cobros.ObtenerResumenCobros;
using Today.Application.Tests.Pedidos;
using Today.Domain.Pedidos;

namespace Today.Application.Tests.Cobros;

public class ObtenerCobrosPendientesCasoDeUsoTests
{
    [Fact]
    public async Task El_resumen_suma_y_cuenta_solo_pedidos_pendientes_de_la_tienda()
    {
        var escenario = new EscenarioPedidos();
        var casoDeUso = new ObtenerResumenCobrosCasoDeUso(escenario.Tiendas, escenario.Pedidos);

        escenario.AgregarPedido(escenario.TiendaA, monto: 100m, estado: EstadoPedido.Pendiente);
        escenario.AgregarPedido(escenario.TiendaA, monto: 250.50m, estado: EstadoPedido.Pendiente);
        escenario.AgregarPedido(escenario.TiendaA, monto: 999m, estado: EstadoPedido.Pagado);
        escenario.AgregarPedido(escenario.TiendaB, monto: 400m, estado: EstadoPedido.Pendiente);
        var eliminado = escenario.AgregarPedido(escenario.TiendaA, monto: 700m, estado: EstadoPedido.Pendiente);
        eliminado.Eliminar(EscenarioPedidos.Ahora);

        var respuesta = await casoDeUso.EjecutarAsync(EscenarioPedidos.UsuarioA, CancellationToken.None);

        Assert.Equal(350.50m, respuesta.Total);
        Assert.Equal(2, respuesta.Cantidad);
    }

    [Fact]
    public async Task El_listado_por_antiguedad_omite_no_pendientes_eliminados_y_ajenos()
    {
        var escenario = new EscenarioPedidos();
        var casoDeUso = new ObtenerCobrosPendientesCasoDeUso(escenario.Tiendas, escenario.Pedidos);
        var fecha = new DateOnly(2026, 12, 30);

        escenario.AgregarPedido(
            escenario.TiendaA,
            cliente: "Más reciente",
            estado: EstadoPedido.Pendiente,
            fechaEntrega: fecha,
            creadoEn: EscenarioPedidos.Ahora.AddDays(-1));
        escenario.AgregarPedido(
            escenario.TiendaA,
            cliente: "Más antiguo",
            estado: EstadoPedido.Pendiente,
            fechaEntrega: fecha,
            creadoEn: EscenarioPedidos.Ahora.AddDays(-5));
        escenario.AgregarPedido(
            escenario.TiendaA,
            cliente: "Pagado",
            estado: EstadoPedido.Pagado,
            fechaEntrega: fecha,
            creadoEn: EscenarioPedidos.Ahora.AddDays(-10));
        escenario.AgregarPedido(
            escenario.TiendaB,
            cliente: "Otra tienda",
            estado: EstadoPedido.Pendiente,
            fechaEntrega: fecha,
            creadoEn: EscenarioPedidos.Ahora.AddDays(-20));

        var respuesta = await casoDeUso.EjecutarAsync(
            EscenarioPedidos.UsuarioA,
            OrdenCobrosPendientes.Antiguedad,
            CancellationToken.None);

        Assert.Equal(["Más antiguo", "Más reciente"], respuesta.Pedidos.Select(p => p.Cliente).ToArray());
    }

    [Fact]
    public async Task El_listado_por_entrega_ordena_por_fecha_y_luego_por_antiguedad()
    {
        var escenario = new EscenarioPedidos();
        var casoDeUso = new ObtenerCobrosPendientesCasoDeUso(escenario.Tiendas, escenario.Pedidos);

        escenario.AgregarPedido(
            escenario.TiendaA,
            cliente: "Entrega posterior",
            estado: EstadoPedido.Pendiente,
            fechaEntrega: new DateOnly(2026, 12, 31),
            creadoEn: EscenarioPedidos.Ahora.AddDays(-10));
        escenario.AgregarPedido(
            escenario.TiendaA,
            cliente: "Entrega anterior reciente",
            estado: EstadoPedido.Pendiente,
            fechaEntrega: new DateOnly(2026, 12, 29),
            creadoEn: EscenarioPedidos.Ahora.AddDays(-1));
        escenario.AgregarPedido(
            escenario.TiendaA,
            cliente: "Entrega anterior antigua",
            estado: EstadoPedido.Pendiente,
            fechaEntrega: new DateOnly(2026, 12, 29),
            creadoEn: EscenarioPedidos.Ahora.AddDays(-5));

        var respuesta = await casoDeUso.EjecutarAsync(
            EscenarioPedidos.UsuarioA,
            OrdenCobrosPendientes.Entrega,
            CancellationToken.None);

        Assert.Equal(
            ["Entrega anterior antigua", "Entrega anterior reciente", "Entrega posterior"],
            respuesta.Pedidos.Select(p => p.Cliente).ToArray());
    }
}
