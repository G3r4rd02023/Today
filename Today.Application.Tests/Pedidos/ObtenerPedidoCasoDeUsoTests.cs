using Today.Application.Excepciones;
using Today.Application.Pedidos.ObtenerPedido;
using Today.Domain.Pedidos;

namespace Today.Application.Tests.Pedidos;

public class ObtenerPedidoCasoDeUsoTests
{
    private readonly EscenarioPedidos _escenario = new();
    private readonly ObtenerPedidoCasoDeUso _casoDeUso;
    private readonly Pedido _pedidoA;
    private readonly Pedido _pedidoB;
    private readonly HistorialEstadoPedido _primerCambio;
    private readonly HistorialEstadoPedido _segundoCambio;

    public ObtenerPedidoCasoDeUsoTests()
    {
        _casoDeUso = new ObtenerPedidoCasoDeUso(_escenario.Tiendas, _escenario.Pedidos);

        _pedidoA = _escenario.AgregarPedido(
            _escenario.TiendaA,
            fechaEntrega: new DateOnly(2026, 12, 30),
            creadoEn: new DateTimeOffset(2026, 12, 28, 8, 0, 0, TimeSpan.Zero));

        _pedidoB = _escenario.AgregarPedido(
            _escenario.TiendaB,
            cliente: "Cliente B",
            telefono: "+1 555 123 4567",
            monto: 99m,
            estado: EstadoPedido.Pagado,
            fechaEntrega: new DateOnly(2026, 12, 31),
            notas: null,
            origen: OrigenPedido.Excel,
            creadoEn: new DateTimeOffset(2026, 12, 28, 9, 0, 0, TimeSpan.Zero));

        _primerCambio = HistorialEstadoPedido.Crear(
            _pedidoA.Id, EstadoPedido.Pendiente, EstadoPedido.Pagado, EscenarioPedidos.Ahora.AddHours(1));
        _segundoCambio = HistorialEstadoPedido.Crear(
            _pedidoA.Id, EstadoPedido.Pagado, EstadoPedido.Entregado, EscenarioPedidos.Ahora.AddHours(2));

        // Se agregan en desorden para comprobar que se devuelve el historial ordenado por fecha.
        _escenario.Pedidos.Historiales.Add(_segundoCambio);
        _escenario.Pedidos.Historiales.Add(_primerCambio);
        _escenario.Pedidos.Historiales.Add(HistorialEstadoPedido.Crear(
            _pedidoB.Id, EstadoPedido.Pendiente, EstadoPedido.Pagado, EscenarioPedidos.Ahora));
    }

    [Fact]
    public async Task Devuelve_el_pedido_con_su_historial_ordenado_por_fecha()
    {
        var respuesta = await _casoDeUso.EjecutarAsync(EscenarioPedidos.UsuarioA, _pedidoA.Id, default);

        Assert.Equal(_pedidoA.Id, respuesta.Id);
        Assert.Equal("María López", respuesta.Cliente);
        Assert.Equal("525512345678", respuesta.Telefono);
        Assert.Equal(250.50m, respuesta.Monto);
        Assert.Equal("Pendiente", respuesta.Estado);
        Assert.Equal(new DateOnly(2026, 12, 30), respuesta.FechaEntrega);
        Assert.Equal("Entregar por la tarde", respuesta.Notas);
        Assert.Equal("Manual", respuesta.Origen);
        Assert.Equal(new DateTimeOffset(2026, 12, 28, 8, 0, 0, TimeSpan.Zero), respuesta.CreadoEn);

        Assert.Equal(2, respuesta.Historial.Count);

        Assert.Equal(_primerCambio.Id, respuesta.Historial[0].Id);
        Assert.Equal("Pendiente", respuesta.Historial[0].EstadoAnterior);
        Assert.Equal("Pagado", respuesta.Historial[0].EstadoNuevo);
        Assert.Equal(EscenarioPedidos.Ahora.AddHours(1), respuesta.Historial[0].Fecha);

        Assert.Equal(_segundoCambio.Id, respuesta.Historial[1].Id);
        Assert.Equal("Pagado", respuesta.Historial[1].EstadoAnterior);
        Assert.Equal("Entregado", respuesta.Historial[1].EstadoNuevo);
        Assert.Equal(EscenarioPedidos.Ahora.AddHours(2), respuesta.Historial[1].Fecha);
    }

    [Fact]
    public async Task Devuelve_el_historial_solo_del_pedido_solicitado()
    {
        var respuesta = await _casoDeUso.EjecutarAsync(EscenarioPedidos.UsuarioB, _pedidoB.Id, default);

        Assert.Equal(_pedidoB.Id, respuesta.Id);
        Assert.Equal("Cliente B", respuesta.Cliente);
        Assert.Equal("15551234567", respuesta.Telefono);
        Assert.Equal(99m, respuesta.Monto);
        Assert.Equal("Pagado", respuesta.Estado);
        Assert.Null(respuesta.Notas);
        Assert.Equal("Excel", respuesta.Origen);
        var historial = Assert.Single(respuesta.Historial);
        Assert.Equal(_pedidoB.Id, _escenario.Pedidos.Historiales.Single(h => h.Id == historial.Id).PedidoId);
    }

    [Fact]
    public async Task Devuelve_historial_vacio_si_el_pedido_no_tuvo_cambios_de_estado()
    {
        var pedidoSinHistorial = _escenario.AgregarPedido(_escenario.TiendaA, cliente: "Sin Historial");

        var respuesta = await _casoDeUso.EjecutarAsync(
            EscenarioPedidos.UsuarioA, pedidoSinHistorial.Id, default);

        Assert.Empty(respuesta.Historial);
        Assert.Equal("Sin Historial", respuesta.Cliente);
    }

    [Fact]
    public async Task No_devuelve_un_pedido_de_otra_tienda()
    {
        var excepcionA = await Assert.ThrowsAsync<NoEncontradoException>(() =>
            _casoDeUso.EjecutarAsync(EscenarioPedidos.UsuarioA, _pedidoB.Id, default));
        var excepcionB = await Assert.ThrowsAsync<NoEncontradoException>(() =>
            _casoDeUso.EjecutarAsync(EscenarioPedidos.UsuarioB, _pedidoA.Id, default));

        Assert.Equal("El pedido no existe.", excepcionA.Message);
        Assert.Equal("El pedido no existe.", excepcionB.Message);
    }

    [Fact]
    public async Task No_devuelve_un_pedido_inexistente()
    {
        var excepcion = await Assert.ThrowsAsync<NoEncontradoException>(() =>
            _casoDeUso.EjecutarAsync(EscenarioPedidos.UsuarioA, Guid.NewGuid(), default));

        Assert.Equal("El pedido no existe.", excepcion.Message);
    }

    [Fact]
    public async Task No_devuelve_un_pedido_eliminado_aunque_conserve_su_historial()
    {
        _pedidoA.Eliminar(EscenarioPedidos.Ahora);

        var excepcion = await Assert.ThrowsAsync<NoEncontradoException>(() =>
            _casoDeUso.EjecutarAsync(EscenarioPedidos.UsuarioA, _pedidoA.Id, default));

        Assert.Equal("El pedido no existe.", excepcion.Message);
        Assert.Equal(2, _escenario.Pedidos.Historiales.Count(h => h.PedidoId == _pedidoA.Id));
    }

    [Fact]
    public async Task No_devuelve_pedidos_si_el_usuario_no_tiene_tienda()
    {
        var excepcion = await Assert.ThrowsAsync<NoEncontradoException>(() =>
            _casoDeUso.EjecutarAsync(EscenarioPedidos.UsuarioC, _pedidoA.Id, default));

        Assert.Equal("Todavía no tienes una tienda configurada.", excepcion.Message);
    }
}
