using Today.Application.Excepciones;
using Today.Application.Pedidos.EliminarPedido;
using Today.Application.Pedidos.ListarPedidos;
using Today.Application.Pedidos.ObtenerPedido;
using Today.Domain.Pedidos;

namespace Today.Application.Tests.Pedidos;

public class EliminarPedidoCasoDeUsoTests
{
    private readonly EscenarioPedidos _escenario = new();
    private readonly EliminarPedidoCasoDeUso _casoDeUso;
    private readonly Pedido _pedidoA;
    private readonly Pedido _pedidoB;
    private readonly HistorialEstadoPedido _historial;

    public EliminarPedidoCasoDeUsoTests()
    {
        _casoDeUso = new EliminarPedidoCasoDeUso(
            _escenario.Tiendas, _escenario.Pedidos, _escenario.Reloj, _escenario.UnitOfWork);

        _pedidoA = _escenario.AgregarPedido(_escenario.TiendaA);
        _pedidoB = _escenario.AgregarPedido(
            _escenario.TiendaB, cliente: "Cliente B", telefono: "+1 555 123 4567");

        _historial = HistorialEstadoPedido.Crear(
            _pedidoA.Id, EstadoPedido.Pendiente, EstadoPedido.Pagado, EscenarioPedidos.Ahora.AddHours(-1));
        _escenario.Pedidos.Historiales.Add(_historial);
    }

    [Fact]
    public async Task Elimina_logicamente_el_pedido_y_conserva_su_historial()
    {
        await _casoDeUso.EjecutarAsync(EscenarioPedidos.UsuarioA, _pedidoA.Id, default);

        Assert.True(_pedidoA.EstaEliminado);
        Assert.Equal(EscenarioPedidos.Ahora, _pedidoA.EliminadoEn);
        Assert.Equal("María López", _pedidoA.ClienteNombre);
        Assert.Equal(250.50m, _pedidoA.Monto);
        Assert.Equal(EstadoPedido.Pendiente, _pedidoA.Estado);

        // El pedido sigue en la tabla (borrado lógico) y su historial no se toca.
        Assert.Contains(_pedidoA, _escenario.Pedidos.Pedidos);
        var historial = Assert.Single(_escenario.Pedidos.Historiales);
        Assert.Equal(_historial.Id, historial.Id);
        Assert.Equal(1, _escenario.UnitOfWork.GuardadoCount);
    }

    [Fact]
    public async Task El_pedido_eliminado_ya_no_se_puede_obtener()
    {
        await _casoDeUso.EjecutarAsync(EscenarioPedidos.UsuarioA, _pedidoA.Id, default);

        var obtener = new ObtenerPedidoCasoDeUso(_escenario.Tiendas, _escenario.Pedidos);
        var excepcion = await Assert.ThrowsAsync<NoEncontradoException>(() =>
            obtener.EjecutarAsync(EscenarioPedidos.UsuarioA, _pedidoA.Id, default));

        Assert.Equal("El pedido no existe.", excepcion.Message);
    }

    [Fact]
    public async Task El_pedido_eliminado_se_oculta_de_los_listados()
    {
        var listar = new ListarPedidosCasoDeUso(_escenario.Tiendas, _escenario.Pedidos);

        var antes = await listar.EjecutarAsync(
            EscenarioPedidos.UsuarioA, new ListarPedidosSolicitud(), default);
        Assert.Equal(1, antes.Total);
        Assert.Equal(_pedidoA.Id, Assert.Single(antes.Pedidos).Id);

        await _casoDeUso.EjecutarAsync(EscenarioPedidos.UsuarioA, _pedidoA.Id, default);

        var despues = await listar.EjecutarAsync(
            EscenarioPedidos.UsuarioA, new ListarPedidosSolicitud(), default);
        Assert.Empty(despues.Pedidos);
        Assert.Equal(0, despues.Total);
    }

    [Fact]
    public async Task No_elimina_pedidos_de_otra_tienda()
    {
        var excepcionA = await Assert.ThrowsAsync<NoEncontradoException>(() =>
            _casoDeUso.EjecutarAsync(EscenarioPedidos.UsuarioA, _pedidoB.Id, default));
        var excepcionB = await Assert.ThrowsAsync<NoEncontradoException>(() =>
            _casoDeUso.EjecutarAsync(EscenarioPedidos.UsuarioB, _pedidoA.Id, default));

        Assert.Equal("El pedido no existe.", excepcionA.Message);
        Assert.Equal("El pedido no existe.", excepcionB.Message);
        Assert.False(_pedidoA.EstaEliminado);
        Assert.False(_pedidoB.EstaEliminado);
        Assert.Equal(0, _escenario.UnitOfWork.GuardadoCount);
    }

    [Fact]
    public async Task No_elimina_un_pedido_inexistente()
    {
        var excepcion = await Assert.ThrowsAsync<NoEncontradoException>(() =>
            _casoDeUso.EjecutarAsync(EscenarioPedidos.UsuarioA, Guid.NewGuid(), default));

        Assert.Equal("El pedido no existe.", excepcion.Message);
        Assert.Equal(0, _escenario.UnitOfWork.GuardadoCount);
    }

    [Fact]
    public async Task Un_pedido_ya_eliminado_responde_NoEncontrado_y_conserva_la_primera_fecha()
    {
        await _casoDeUso.EjecutarAsync(EscenarioPedidos.UsuarioA, _pedidoA.Id, default);
        var primeraFecha = _pedidoA.EliminadoEn;

        _escenario.Reloj.Ahora = EscenarioPedidos.Ahora.AddHours(1);

        var excepcion = await Assert.ThrowsAsync<NoEncontradoException>(() =>
            _casoDeUso.EjecutarAsync(EscenarioPedidos.UsuarioA, _pedidoA.Id, default));

        Assert.Equal("El pedido no existe.", excepcion.Message);
        Assert.Equal(primeraFecha, _pedidoA.EliminadoEn);
        Assert.Equal(1, _escenario.UnitOfWork.GuardadoCount);
    }

    [Fact]
    public async Task No_elimina_si_el_usuario_no_tiene_tienda()
    {
        var excepcion = await Assert.ThrowsAsync<NoEncontradoException>(() =>
            _casoDeUso.EjecutarAsync(EscenarioPedidos.UsuarioC, _pedidoA.Id, default));

        Assert.Equal("Todavía no tienes una tienda configurada.", excepcion.Message);
        Assert.False(_pedidoA.EstaEliminado);
        Assert.Equal(0, _escenario.UnitOfWork.GuardadoCount);
    }
}
