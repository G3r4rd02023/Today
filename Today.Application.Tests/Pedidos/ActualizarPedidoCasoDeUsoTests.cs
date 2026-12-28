using System.Globalization;
using Today.Application.Excepciones;
using Today.Application.Pedidos.ActualizarPedido;
using Today.Domain.Excepciones;
using Today.Domain.Pedidos;

namespace Today.Application.Tests.Pedidos;

public class ActualizarPedidoCasoDeUsoTests
{
    private static readonly DateOnly FechaOriginal = new(2026, 12, 30);
    private static readonly DateOnly FechaNueva = new(2027, 1, 5);

    private readonly EscenarioPedidos _escenario = new();
    private readonly ActualizarPedidoCasoDeUso _casoDeUso;
    private readonly Pedido _pedidoA;
    private readonly Pedido _pedidoB;
    private readonly HistorialEstadoPedido _historial;

    public ActualizarPedidoCasoDeUsoTests()
    {
        _casoDeUso = new ActualizarPedidoCasoDeUso(
            _escenario.Tiendas, _escenario.Pedidos, _escenario.UnitOfWork);

        var creadoEn = new DateTimeOffset(2026, 12, 28, 8, 0, 0, TimeSpan.Zero);
        _pedidoA = _escenario.AgregarPedido(
            _escenario.TiendaA,
            fechaEntrega: FechaOriginal,
            creadoEn: creadoEn);

        _pedidoB = _escenario.AgregarPedido(
            _escenario.TiendaB,
            cliente: "Cliente B",
            telefono: "+1 555 123 4567",
            monto: 99m,
            estado: EstadoPedido.Pagado);

        _historial = HistorialEstadoPedido.Crear(
            _pedidoA.Id, EstadoPedido.Pendiente, EstadoPedido.Pagado, EscenarioPedidos.Ahora);
        _escenario.Pedidos.Historiales.Add(_historial);
    }

    private static ActualizarPedidoSolicitud SolicitudValida(
        string cliente = "Carlos Ruiz",
        string telefono = "+1 (555) 123-4567",
        decimal monto = 99.99m,
        DateOnly? fechaEntrega = null,
        string? notas = "Nueva nota") =>
        new(cliente, telefono, monto, fechaEntrega ?? FechaNueva, notas);

    private void AssertDatosOriginales()
    {
        Assert.Equal("María López", _pedidoA.ClienteNombre);
        Assert.Equal("525512345678", _pedidoA.Telefono.Valor);
        Assert.Equal(250.50m, _pedidoA.Monto);
        Assert.Equal(FechaOriginal, _pedidoA.FechaEntrega);
        Assert.Equal("Entregar por la tarde", _pedidoA.Notas);
        Assert.Equal(EstadoPedido.Pendiente, _pedidoA.Estado);
        Assert.Equal(OrigenPedido.Manual, _pedidoA.Origen);
        Assert.Equal(new DateTimeOffset(2026, 12, 28, 8, 0, 0, TimeSpan.Zero), _pedidoA.CreadoEn);
        Assert.Equal(_escenario.TiendaA.Id, _pedidoA.TiendaId);
    }

    private void AssertPedidoOriginalIntacto()
    {
        AssertDatosOriginales();
        Assert.False(_pedidoA.EstaEliminado);
    }

    [Fact]
    public async Task Actualiza_los_datos_editables_y_conserva_estado_origen_y_creacion()
    {
        var respuesta = await _casoDeUso.EjecutarAsync(
            EscenarioPedidos.UsuarioA,
            _pedidoA.Id,
            new ActualizarPedidoSolicitud(
                "  Carlos Ruiz  ",
                "+1 (555) 123-4567",
                99.99m,
                FechaNueva,
                "  Nueva nota  "),
            default);

        Assert.Equal(_pedidoA.Id, respuesta.Id);
        Assert.Equal("Carlos Ruiz", respuesta.Cliente);
        Assert.Equal("15551234567", respuesta.Telefono);
        Assert.Equal(99.99m, respuesta.Monto);
        Assert.Equal("Pendiente", respuesta.Estado);
        Assert.Equal(FechaNueva, respuesta.FechaEntrega);
        Assert.Equal("Nueva nota", respuesta.Notas);
        Assert.Equal("Manual", respuesta.Origen);
        Assert.Equal(new DateTimeOffset(2026, 12, 28, 8, 0, 0, TimeSpan.Zero), respuesta.CreadoEn);

        Assert.Equal("Carlos Ruiz", _pedidoA.ClienteNombre);
        Assert.Equal("15551234567", _pedidoA.Telefono.Valor);
        Assert.Equal(99.99m, _pedidoA.Monto);
        Assert.Equal(EstadoPedido.Pendiente, _pedidoA.Estado);
        Assert.Equal(FechaNueva, _pedidoA.FechaEntrega);
        Assert.Equal("Nueva nota", _pedidoA.Notas);
        Assert.Equal(OrigenPedido.Manual, _pedidoA.Origen);
        Assert.Equal(new DateTimeOffset(2026, 12, 28, 8, 0, 0, TimeSpan.Zero), _pedidoA.CreadoEn);
        Assert.Equal(_escenario.TiendaA.Id, _pedidoA.TiendaId);
        Assert.Equal(1, _escenario.UnitOfWork.GuardadoCount);
        Assert.Equal(new[] { _historial.Id }, _escenario.Pedidos.Historiales.Select(h => h.Id).ToArray());
    }

    [Fact]
    public async Task Permite_quitar_las_notas()
    {
        var respuesta = await _casoDeUso.EjecutarAsync(
            EscenarioPedidos.UsuarioA, _pedidoA.Id, SolicitudValida(notas: "   "), default);

        Assert.Null(respuesta.Notas);
        Assert.Null(_pedidoA.Notas);
        Assert.Equal(1, _escenario.UnitOfWork.GuardadoCount);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-0.01")]
    [InlineData("-100")]
    public async Task Rechaza_un_monto_menor_o_igual_a_cero_sin_modificar_ni_guardar(string monto)
    {
        var valor = decimal.Parse(monto, CultureInfo.InvariantCulture);

        var excepcion = await Assert.ThrowsAsync<DominioException>(() =>
            _casoDeUso.EjecutarAsync(
                EscenarioPedidos.UsuarioA, _pedidoA.Id, SolicitudValida(monto: valor), default));

        Assert.Equal("El monto debe ser mayor que cero.", excepcion.Message);
        AssertPedidoOriginalIntacto();
        Assert.Equal(0, _escenario.UnitOfWork.GuardadoCount);
    }

    [Theory]
    [InlineData("0.001")]
    [InlineData("10.555")]
    public async Task Rechaza_un_monto_con_mas_de_dos_decimales_sin_modificar_ni_guardar(string monto)
    {
        var valor = decimal.Parse(monto, CultureInfo.InvariantCulture);

        var excepcion = await Assert.ThrowsAsync<DominioException>(() =>
            _casoDeUso.EjecutarAsync(
                EscenarioPedidos.UsuarioA, _pedidoA.Id, SolicitudValida(monto: valor), default));

        Assert.Equal("El monto no puede tener más de dos decimales.", excepcion.Message);
        AssertPedidoOriginalIntacto();
        Assert.Equal(0, _escenario.UnitOfWork.GuardadoCount);
    }

    [Theory]
    [InlineData("1234567")]
    [InlineData("1234567890123456")]
    [InlineData("abc12345")]
    public async Task Rechaza_un_telefono_invalido_sin_modificar_ni_guardar(string telefono)
    {
        var excepcion = await Assert.ThrowsAsync<DominioException>(() =>
            _casoDeUso.EjecutarAsync(
                EscenarioPedidos.UsuarioA, _pedidoA.Id, SolicitudValida(telefono: telefono), default));

        Assert.Equal("El teléfono debe incluir el código de país y tener entre 8 y 15 dígitos.", excepcion.Message);
        AssertPedidoOriginalIntacto();
        Assert.Equal(0, _escenario.UnitOfWork.GuardadoCount);
    }

    [Fact]
    public async Task Rechaza_una_fecha_de_entrega_por_defecto_sin_modificar_ni_guardar()
    {
        var excepcion = await Assert.ThrowsAsync<DominioException>(() =>
            _casoDeUso.EjecutarAsync(
                EscenarioPedidos.UsuarioA, _pedidoA.Id, SolicitudValida(fechaEntrega: default(DateOnly)), default));

        Assert.Equal("La fecha de entrega es obligatoria.", excepcion.Message);
        AssertPedidoOriginalIntacto();
        Assert.Equal(0, _escenario.UnitOfWork.GuardadoCount);
    }

    [Theory]
    [InlineData("A")]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Rechaza_un_cliente_invalido_sin_modificar_ni_guardar(string cliente)
    {
        var excepcion = await Assert.ThrowsAsync<DominioException>(() =>
            _casoDeUso.EjecutarAsync(
                EscenarioPedidos.UsuarioA, _pedidoA.Id, SolicitudValida(cliente: cliente), default));

        Assert.Equal("El nombre del cliente debe tener entre 2 y 80 caracteres.", excepcion.Message);
        AssertPedidoOriginalIntacto();
        Assert.Equal(0, _escenario.UnitOfWork.GuardadoCount);
    }

    [Fact]
    public async Task Rechaza_un_cliente_de_mas_de_80_caracteres_sin_modificar_ni_guardar()
    {
        var excepcion = await Assert.ThrowsAsync<DominioException>(() =>
            _casoDeUso.EjecutarAsync(
                EscenarioPedidos.UsuarioA,
                _pedidoA.Id,
                SolicitudValida(cliente: new string('c', Pedido.LongitudMaximaCliente + 1)),
                default));

        Assert.Equal("El nombre del cliente debe tener entre 2 y 80 caracteres.", excepcion.Message);
        AssertPedidoOriginalIntacto();
        Assert.Equal(0, _escenario.UnitOfWork.GuardadoCount);
    }

    [Fact]
    public async Task Rechaza_notas_de_mas_de_500_caracteres_sin_modificar_ni_guardar()
    {
        var excepcion = await Assert.ThrowsAsync<DominioException>(() =>
            _casoDeUso.EjecutarAsync(
                EscenarioPedidos.UsuarioA,
                _pedidoA.Id,
                SolicitudValida(notas: new string('n', Pedido.LongitudMaximaNotas + 1)),
                default));

        Assert.Equal("Las notas no pueden superar 500 caracteres.", excepcion.Message);
        AssertPedidoOriginalIntacto();
        Assert.Equal(0, _escenario.UnitOfWork.GuardadoCount);
    }

    [Fact]
    public async Task No_actualiza_pedidos_de_otra_tienda()
    {
        var excepcionA = await Assert.ThrowsAsync<NoEncontradoException>(() =>
            _casoDeUso.EjecutarAsync(EscenarioPedidos.UsuarioA, _pedidoB.Id, SolicitudValida(), default));
        var excepcionB = await Assert.ThrowsAsync<NoEncontradoException>(() =>
            _casoDeUso.EjecutarAsync(EscenarioPedidos.UsuarioB, _pedidoA.Id, SolicitudValida(), default));

        Assert.Equal("El pedido no existe.", excepcionA.Message);
        Assert.Equal("El pedido no existe.", excepcionB.Message);
        Assert.Equal("Cliente B", _pedidoB.ClienteNombre);
        Assert.Equal("15551234567", _pedidoB.Telefono.Valor);
        Assert.Equal(99m, _pedidoB.Monto);
        AssertPedidoOriginalIntacto();
        Assert.Equal(0, _escenario.UnitOfWork.GuardadoCount);
    }

    [Fact]
    public async Task No_actualiza_un_pedido_inexistente()
    {
        var excepcion = await Assert.ThrowsAsync<NoEncontradoException>(() =>
            _casoDeUso.EjecutarAsync(EscenarioPedidos.UsuarioA, Guid.NewGuid(), SolicitudValida(), default));

        Assert.Equal("El pedido no existe.", excepcion.Message);
        AssertPedidoOriginalIntacto();
        Assert.Equal(0, _escenario.UnitOfWork.GuardadoCount);
    }

    [Fact]
    public async Task No_actualiza_un_pedido_eliminado()
    {
        var fechaEliminacion = EscenarioPedidos.Ahora.AddHours(-1);
        _pedidoA.Eliminar(fechaEliminacion);

        var excepcion = await Assert.ThrowsAsync<NoEncontradoException>(() =>
            _casoDeUso.EjecutarAsync(EscenarioPedidos.UsuarioA, _pedidoA.Id, SolicitudValida(), default));

        Assert.Equal("El pedido no existe.", excepcion.Message);
        AssertDatosOriginales();
        Assert.Equal(fechaEliminacion, _pedidoA.EliminadoEn);
        Assert.Equal(0, _escenario.UnitOfWork.GuardadoCount);
    }

    [Fact]
    public async Task No_actualiza_si_el_usuario_no_tiene_tienda()
    {
        var excepcion = await Assert.ThrowsAsync<NoEncontradoException>(() =>
            _casoDeUso.EjecutarAsync(EscenarioPedidos.UsuarioC, _pedidoA.Id, SolicitudValida(), default));

        Assert.Equal("Todavía no tienes una tienda configurada.", excepcion.Message);
        AssertPedidoOriginalIntacto();
        Assert.Equal(0, _escenario.UnitOfWork.GuardadoCount);
    }
}
