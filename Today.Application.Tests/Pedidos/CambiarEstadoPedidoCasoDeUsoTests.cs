using Today.Application.Excepciones;
using Today.Application.Pedidos.CambiarEstadoPedido;
using Today.Domain.Excepciones;
using Today.Domain.Pedidos;

namespace Today.Application.Tests.Pedidos;

public class CambiarEstadoPedidoCasoDeUsoTests
{
    private readonly EscenarioPedidos _escenario = new();
    private readonly CambiarEstadoPedidoCasoDeUso _casoDeUso;
    private readonly Pedido _pedidoA;
    private readonly Pedido _pedidoB;

    public CambiarEstadoPedidoCasoDeUsoTests()
    {
        _casoDeUso = new CambiarEstadoPedidoCasoDeUso(
            _escenario.Tiendas, _escenario.Pedidos, _escenario.Reloj, _escenario.UnitOfWork);

        _pedidoA = _escenario.AgregarPedido(_escenario.TiendaA);
        _pedidoB = _escenario.AgregarPedido(
            _escenario.TiendaB, cliente: "Cliente B", telefono: "+1 555 123 4567");
    }

    [Fact]
    public async Task Cambia_el_estado_y_registra_el_historial_con_la_fecha_del_reloj()
    {
        var respuesta = await _casoDeUso.EjecutarAsync(
            EscenarioPedidos.UsuarioA,
            _pedidoA.Id,
            new CambiarEstadoPedidoSolicitud("Pagado"),
            default);

        Assert.Equal(_pedidoA.Id, respuesta.Id);
        Assert.Equal("Pagado", respuesta.Estado);
        Assert.Equal("María López", respuesta.Cliente);
        Assert.Equal("Entregar por la tarde", respuesta.Notas);
        Assert.Equal("Manual", respuesta.Origen);
        Assert.Equal(EstadoPedido.Pagado, _pedidoA.Estado);

        var historial = Assert.Single(_escenario.Pedidos.Historiales);
        Assert.NotEqual(Guid.Empty, historial.Id);
        Assert.Equal(_pedidoA.Id, historial.PedidoId);
        Assert.Equal(EstadoPedido.Pendiente, historial.EstadoAnterior);
        Assert.Equal(EstadoPedido.Pagado, historial.EstadoNuevo);
        Assert.Equal(EscenarioPedidos.Ahora, historial.Fecha);
        Assert.Equal(1, _escenario.UnitOfWork.GuardadoCount);
    }

    [Theory]
    [InlineData(EstadoPedido.Pendiente, EstadoPedido.Pagado)]
    [InlineData(EstadoPedido.Pendiente, EstadoPedido.Entregado)]
    [InlineData(EstadoPedido.Pagado, EstadoPedido.Pendiente)]
    [InlineData(EstadoPedido.Pagado, EstadoPedido.Entregado)]
    [InlineData(EstadoPedido.Entregado, EstadoPedido.Pendiente)]
    [InlineData(EstadoPedido.Entregado, EstadoPedido.Pagado)]
    public async Task Permite_transiciones_libres_entre_los_tres_estados(
        EstadoPedido estadoInicial,
        EstadoPedido estadoNuevo)
    {
        var pedido = estadoInicial == EstadoPedido.Pendiente
            ? _pedidoA
            : _escenario.AgregarPedido(_escenario.TiendaA, estado: estadoInicial);

        var respuesta = await _casoDeUso.EjecutarAsync(
            EscenarioPedidos.UsuarioA,
            pedido.Id,
            new CambiarEstadoPedidoSolicitud(estadoNuevo.ToString()),
            default);

        Assert.Equal(estadoNuevo.ToString(), respuesta.Estado);
        Assert.Equal(estadoNuevo, pedido.Estado);
        var historial = Assert.Single(_escenario.Pedidos.Historiales);
        Assert.Equal(pedido.Id, historial.PedidoId);
        Assert.Equal(estadoInicial, historial.EstadoAnterior);
        Assert.Equal(estadoNuevo, historial.EstadoNuevo);
        Assert.Equal(1, _escenario.UnitOfWork.GuardadoCount);
    }

    [Theory]
    [InlineData(EstadoPedido.Pendiente)]
    [InlineData(EstadoPedido.Pagado)]
    [InlineData(EstadoPedido.Entregado)]
    public async Task Cambiar_al_mismo_estado_no_modifica_no_guarda_ni_crea_historial(EstadoPedido estado)
    {
        var pedido = _escenario.AgregarPedido(_escenario.TiendaA, estado: estado);

        var respuesta = await _casoDeUso.EjecutarAsync(
            EscenarioPedidos.UsuarioA,
            pedido.Id,
            new CambiarEstadoPedidoSolicitud(estado.ToString()),
            default);

        Assert.Equal(estado.ToString(), respuesta.Estado);
        Assert.Equal(estado, pedido.Estado);
        Assert.Empty(_escenario.Pedidos.Historiales);
        Assert.Equal(0, _escenario.UnitOfWork.GuardadoCount);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("pendiente")]
    [InlineData("PAGADO")]
    [InlineData("1")]
    [InlineData("Cancelado")]
    [InlineData("Pendiente, Pagado")]
    public async Task Rechaza_un_estado_invalido_sin_modificar_ni_guardar(string? estado)
    {
        var excepcion = await Assert.ThrowsAsync<DominioException>(() =>
            _casoDeUso.EjecutarAsync(
                EscenarioPedidos.UsuarioA,
                _pedidoA.Id,
                new CambiarEstadoPedidoSolicitud(estado!),
                default));

        Assert.Equal("El estado debe ser Pendiente, Pagado o Entregado.", excepcion.Message);
        Assert.Equal(EstadoPedido.Pendiente, _pedidoA.Estado);
        Assert.Empty(_escenario.Pedidos.Historiales);
        Assert.Equal(0, _escenario.UnitOfWork.GuardadoCount);
    }

    [Fact]
    public async Task Acepta_el_nombre_del_estado_con_espacios_alrededor()
    {
        var respuesta = await _casoDeUso.EjecutarAsync(
            EscenarioPedidos.UsuarioA,
            _pedidoA.Id,
            new CambiarEstadoPedidoSolicitud("  Entregado  "),
            default);

        Assert.Equal("Entregado", respuesta.Estado);
        Assert.Equal(EstadoPedido.Entregado, _pedidoA.Estado);
    }

    [Fact]
    public async Task No_cambia_el_estado_de_un_pedido_de_otra_tienda()
    {
        var excepcionA = await Assert.ThrowsAsync<NoEncontradoException>(() =>
            _casoDeUso.EjecutarAsync(
                EscenarioPedidos.UsuarioA, _pedidoB.Id, new CambiarEstadoPedidoSolicitud("Pagado"), default));
        var excepcionB = await Assert.ThrowsAsync<NoEncontradoException>(() =>
            _casoDeUso.EjecutarAsync(
                EscenarioPedidos.UsuarioB, _pedidoA.Id, new CambiarEstadoPedidoSolicitud("Pagado"), default));

        Assert.Equal("El pedido no existe.", excepcionA.Message);
        Assert.Equal("El pedido no existe.", excepcionB.Message);
        Assert.Equal(EstadoPedido.Pendiente, _pedidoA.Estado);
        Assert.Equal(EstadoPedido.Pendiente, _pedidoB.Estado);
        Assert.Empty(_escenario.Pedidos.Historiales);
        Assert.Equal(0, _escenario.UnitOfWork.GuardadoCount);
    }

    [Fact]
    public async Task No_cambia_el_estado_de_un_pedido_inexistente()
    {
        var excepcion = await Assert.ThrowsAsync<NoEncontradoException>(() =>
            _casoDeUso.EjecutarAsync(
                EscenarioPedidos.UsuarioA, Guid.NewGuid(), new CambiarEstadoPedidoSolicitud("Pagado"), default));

        Assert.Equal("El pedido no existe.", excepcion.Message);
        Assert.Empty(_escenario.Pedidos.Historiales);
        Assert.Equal(0, _escenario.UnitOfWork.GuardadoCount);
    }

    [Fact]
    public async Task Un_pedido_inexistente_responde_NoEncontrado_aunque_el_estado_sea_invalido()
    {
        var excepcion = await Assert.ThrowsAsync<NoEncontradoException>(() =>
            _casoDeUso.EjecutarAsync(
                EscenarioPedidos.UsuarioA, Guid.NewGuid(), new CambiarEstadoPedidoSolicitud("Invalido"), default));

        Assert.Equal("El pedido no existe.", excepcion.Message);
        Assert.Equal(0, _escenario.UnitOfWork.GuardadoCount);
    }

    [Fact]
    public async Task No_cambia_el_estado_de_un_pedido_eliminado()
    {
        _pedidoA.Eliminar(EscenarioPedidos.Ahora.AddHours(-1));

        var excepcion = await Assert.ThrowsAsync<NoEncontradoException>(() =>
            _casoDeUso.EjecutarAsync(
                EscenarioPedidos.UsuarioA, _pedidoA.Id, new CambiarEstadoPedidoSolicitud("Pagado"), default));

        Assert.Equal("El pedido no existe.", excepcion.Message);
        Assert.Equal(EstadoPedido.Pendiente, _pedidoA.Estado);
        Assert.Empty(_escenario.Pedidos.Historiales);
        Assert.Equal(0, _escenario.UnitOfWork.GuardadoCount);
    }

    [Fact]
    public async Task No_cambia_estado_si_el_usuario_no_tiene_tienda()
    {
        var excepcion = await Assert.ThrowsAsync<NoEncontradoException>(() =>
            _casoDeUso.EjecutarAsync(
                EscenarioPedidos.UsuarioC, _pedidoA.Id, new CambiarEstadoPedidoSolicitud("Pagado"), default));

        Assert.Equal("Todavía no tienes una tienda configurada.", excepcion.Message);
        Assert.Equal(EstadoPedido.Pendiente, _pedidoA.Estado);
        Assert.Empty(_escenario.Pedidos.Historiales);
        Assert.Equal(0, _escenario.UnitOfWork.GuardadoCount);
    }

    [Fact]
    public async Task Acumula_una_entrada_de_historial_por_cada_cambio_con_su_fecha()
    {
        var primerMomento = EscenarioPedidos.Ahora;
        var segundoMomento = primerMomento.AddHours(2);

        await _casoDeUso.EjecutarAsync(
            EscenarioPedidos.UsuarioA, _pedidoA.Id, new CambiarEstadoPedidoSolicitud("Pagado"), default);

        _escenario.Reloj.Ahora = segundoMomento;

        var respuesta = await _casoDeUso.EjecutarAsync(
            EscenarioPedidos.UsuarioA, _pedidoA.Id, new CambiarEstadoPedidoSolicitud("Entregado"), default);

        Assert.Equal("Entregado", respuesta.Estado);
        Assert.Equal(EstadoPedido.Entregado, _pedidoA.Estado);
        Assert.Equal(2, _escenario.Pedidos.Historiales.Count);

        var primero = _escenario.Pedidos.Historiales[0];
        Assert.Equal(_pedidoA.Id, primero.PedidoId);
        Assert.Equal(EstadoPedido.Pendiente, primero.EstadoAnterior);
        Assert.Equal(EstadoPedido.Pagado, primero.EstadoNuevo);
        Assert.Equal(primerMomento, primero.Fecha);

        var segundo = _escenario.Pedidos.Historiales[1];
        Assert.Equal(_pedidoA.Id, segundo.PedidoId);
        Assert.Equal(EstadoPedido.Pagado, segundo.EstadoAnterior);
        Assert.Equal(EstadoPedido.Entregado, segundo.EstadoNuevo);
        Assert.Equal(segundoMomento, segundo.Fecha);

        Assert.NotEqual(primero.Id, segundo.Id);
        Assert.Equal(2, _escenario.UnitOfWork.GuardadoCount);
    }
}
