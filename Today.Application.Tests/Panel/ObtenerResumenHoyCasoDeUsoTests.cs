using Today.Application.Excepciones;
using Today.Application.Panel.ObtenerResumenHoy;
using Today.Application.Tests.Pedidos;
using Today.Domain.Pedidos;

namespace Today.Application.Tests.Panel;

public class ObtenerResumenHoyCasoDeUsoTests
{
    [Theory]
    [InlineData("UTC", 2026, 12, 28)]
    [InlineData("America/Mexico_City", 2026, 12, 27)]
    [InlineData("Asia/Tokyo", 2026, 12, 28)]
    public async Task Calcula_hoy_en_la_zona_horaria_de_la_tienda(
        string zonaHorariaId,
        int anio,
        int mes,
        int dia)
    {
        var escenario = new EscenarioPedidos();
        escenario.TiendaA.CambiarZonaHoraria(zonaHorariaId);
        escenario.Reloj.Ahora = new DateTimeOffset(2026, 12, 28, 5, 30, 0, TimeSpan.Zero);
        var casoDeUso = new ObtenerResumenHoyCasoDeUso(
            escenario.Tiendas,
            escenario.Pedidos,
            escenario.Reloj);
        var fechaLocal = new DateOnly(anio, mes, dia);

        escenario.AgregarPedido(
            escenario.TiendaA,
            cliente: "En la fecha local",
            fechaEntrega: fechaLocal);
        escenario.AgregarPedido(
            escenario.TiendaA,
            cliente: "Fuera de la fecha local",
            fechaEntrega: fechaLocal.AddDays(1));

        var respuesta = await casoDeUso.EjecutarAsync(EscenarioPedidos.UsuarioA, CancellationToken.None);

        Assert.Equal(1, respuesta.EntregasHoy.Total);
        Assert.Equal("En la fecha local", respuesta.EntregasHoy.Pedidos[0].Cliente);
        Assert.Equal(fechaLocal, respuesta.EntregasHoy.Pedidos[0].FechaEntrega);
    }

    [Fact]
    public async Task Calcula_la_zona_a_partir_del_instante_y_no_del_offset_original()
    {
        var escenario = new EscenarioPedidos();
        escenario.TiendaA.CambiarZonaHoraria("America/Mexico_City");
        // Este offset representa el mismo instante que 05:30 UTC: en Ciudad de México aún es el día anterior.
        escenario.Reloj.Ahora = new DateTimeOffset(2026, 12, 28, 0, 30, 0, TimeSpan.FromHours(-5));
        var casoDeUso = new ObtenerResumenHoyCasoDeUso(
            escenario.Tiendas,
            escenario.Pedidos,
            escenario.Reloj);

        escenario.AgregarPedido(
            escenario.TiendaA,
            cliente: "Ayer en México",
            fechaEntrega: new DateOnly(2026, 12, 27));

        var respuesta = await casoDeUso.EjecutarAsync(EscenarioPedidos.UsuarioA, CancellationToken.None);

        Assert.Equal(1, respuesta.EntregasHoy.Total);
        Assert.Equal("Ayer en México", respuesta.EntregasHoy.Pedidos[0].Cliente);
    }

    [Fact]
    public async Task Usa_la_fecha_local_de_la_tienda_y_omite_los_pedidos_de_otra_fecha()
    {
        var escenario = new EscenarioPedidos();
        escenario.TiendaA.CambiarZonaHoraria("America/Mexico_City");
        escenario.Reloj.Ahora = new DateTimeOffset(2026, 12, 28, 5, 30, 0, TimeSpan.Zero);
        var casoDeUso = new ObtenerResumenHoyCasoDeUso(
            escenario.Tiendas,
            escenario.Pedidos,
            escenario.Reloj);

        escenario.AgregarPedido(
            escenario.TiendaA,
            cliente: "Pedido de hoy local",
            fechaEntrega: new DateOnly(2026, 12, 27));
        escenario.AgregarPedido(
            escenario.TiendaA,
            cliente: "Pedido de mañana",
            fechaEntrega: new DateOnly(2026, 12, 28));

        var respuesta = await casoDeUso.EjecutarAsync(EscenarioPedidos.UsuarioA, CancellationToken.None);

        Assert.Equal(1, respuesta.EntregasHoy.Total);
        Assert.Equal("Pedido de hoy local", respuesta.EntregasHoy.Pedidos[0].Cliente);
        Assert.Equal(new DateOnly(2026, 12, 27), respuesta.EntregasHoy.Pedidos[0].FechaEntrega);
    }

    [Fact]
    public async Task Aisla_la_tienda_y_ordena_pendientes_pagados_y_entregados_por_cliente()
    {
        var escenario = new EscenarioPedidos();
        escenario.TiendaA.CambiarZonaHoraria("UTC");
        escenario.Reloj.Ahora = new DateTimeOffset(2026, 12, 28, 12, 0, 0, TimeSpan.Zero);
        var fecha = new DateOnly(2026, 12, 28);
        var casoDeUso = new ObtenerResumenHoyCasoDeUso(
            escenario.Tiendas,
            escenario.Pedidos,
            escenario.Reloj);

        escenario.AgregarPedido(escenario.TiendaA, "Zoe", estado: EstadoPedido.Entregado, fechaEntrega: fecha);
        escenario.AgregarPedido(escenario.TiendaA, "Bruno", estado: EstadoPedido.Pagado, fechaEntrega: fecha);
        escenario.AgregarPedido(escenario.TiendaA, "Ana", estado: EstadoPedido.Pendiente, fechaEntrega: fecha);
        escenario.AgregarPedido(escenario.TiendaB, "Pedido ajeno", fechaEntrega: fecha);
        var eliminado = escenario.AgregarPedido(escenario.TiendaA, "Eliminado", fechaEntrega: fecha);
        eliminado.Eliminar(escenario.Reloj.Ahora);

        var respuesta = await casoDeUso.EjecutarAsync(EscenarioPedidos.UsuarioA, CancellationToken.None);

        Assert.Equal(3, respuesta.EntregasHoy.Total);
        Assert.Equal(
            ["Ana", "Bruno", "Zoe"],
            respuesta.EntregasHoy.Pedidos.Select(p => p.Cliente).ToArray());
    }

    [Fact]
    public async Task Sin_tienda_configurada_responde_con_error()
    {
        var escenario = new EscenarioPedidos();
        var casoDeUso = new ObtenerResumenHoyCasoDeUso(
            escenario.Tiendas,
            escenario.Pedidos,
            escenario.Reloj);

        await Assert.ThrowsAsync<NoEncontradoException>(() =>
            casoDeUso.EjecutarAsync(EscenarioPedidos.UsuarioC, CancellationToken.None));
    }
}
