using System.Globalization;
using Today.Application.Excepciones;
using Today.Application.Pedidos.CrearPedido;
using Today.Domain.Excepciones;
using Today.Domain.Pedidos;

namespace Today.Application.Tests.Pedidos;

public class CrearPedidoCasoDeUsoTests
{
    private static readonly DateOnly FechaEntrega = new(2026, 12, 30);

    private readonly EscenarioPedidos _escenario = new();
    private readonly CrearPedidoCasoDeUso _casoDeUso;

    public CrearPedidoCasoDeUsoTests()
    {
        _casoDeUso = new CrearPedidoCasoDeUso(
            _escenario.Tiendas,
            _escenario.Pedidos,
            _escenario.Reloj,
            _escenario.UnitOfWork);
    }

    private static CrearPedidoSolicitud SolicitudValida(
        string? cliente = "María López",
        string? telefono = "+52 55 1234 5678",
        decimal monto = 250.50m,
        DateOnly? fechaEntrega = null,
        string? notas = "Entregar por la tarde",
        string? estado = null) =>
        new(cliente!, telefono!, monto, fechaEntrega ?? FechaEntrega, notas, estado);

    [Fact]
    public async Task Crea_el_pedido_pendiente_y_manual_con_los_datos_normalizados()
    {
        var respuesta = await _casoDeUso.EjecutarAsync(
            EscenarioPedidos.UsuarioA,
            new CrearPedidoSolicitud(
                "  María López  ",
                "+52 (55) 1234-5678",
                250.50m,
                FechaEntrega,
                "  Entregar por la tarde  "),
            default);

        Assert.NotEqual(Guid.Empty, respuesta.Id);
        Assert.Equal("María López", respuesta.Cliente);
        Assert.Equal("525512345678", respuesta.Telefono);
        Assert.Equal(250.50m, respuesta.Monto);
        Assert.Equal("Pendiente", respuesta.Estado);
        Assert.Equal(FechaEntrega, respuesta.FechaEntrega);
        Assert.Equal("Entregar por la tarde", respuesta.Notas);
        Assert.Equal("Manual", respuesta.Origen);
        Assert.Equal(EscenarioPedidos.Ahora, respuesta.CreadoEn);

        var pedido = Assert.Single(_escenario.Pedidos.Pedidos);
        Assert.Equal(respuesta.Id, pedido.Id);
        Assert.Equal(_escenario.TiendaA.Id, pedido.TiendaId);
        Assert.Equal("María López", pedido.ClienteNombre);
        Assert.Equal("525512345678", pedido.Telefono.Valor);
        Assert.Equal(250.50m, pedido.Monto);
        Assert.Equal(EstadoPedido.Pendiente, pedido.Estado);
        Assert.Equal(FechaEntrega, pedido.FechaEntrega);
        Assert.Equal("Entregar por la tarde", pedido.Notas);
        Assert.Equal(OrigenPedido.Manual, pedido.Origen);
        Assert.Equal(EscenarioPedidos.Ahora, pedido.CreadoEn);
        Assert.False(pedido.EstaEliminado);
        Assert.Equal(1, _escenario.UnitOfWork.GuardadoCount);
        Assert.Empty(_escenario.Pedidos.Historiales);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Estado_nulo_o_vacio_se_guarda_como_Pendiente(string? estado)
    {
        var respuesta = await _casoDeUso.EjecutarAsync(
            EscenarioPedidos.UsuarioA,
            SolicitudValida(estado: estado),
            default);

        Assert.Equal("Pendiente", respuesta.Estado);
        Assert.Equal(EstadoPedido.Pendiente, Assert.Single(_escenario.Pedidos.Pedidos).Estado);
    }

    [Theory]
    [InlineData("Pendiente", "Pendiente")]
    [InlineData("Pagado", "Pagado")]
    [InlineData("Entregado", "Entregado")]
    [InlineData("  Pagado  ", "Pagado")]
    public async Task Acepta_un_estado_inicial_valido(string estado, string esperado)
    {
        var respuesta = await _casoDeUso.EjecutarAsync(
            EscenarioPedidos.UsuarioA,
            SolicitudValida(estado: estado),
            default);

        Assert.Equal(esperado, respuesta.Estado);
        Assert.Equal(esperado, Assert.Single(_escenario.Pedidos.Pedidos).Estado.ToString());
    }

    [Theory]
    [InlineData("pendiente")]
    [InlineData("PAGADO")]
    [InlineData("1")]
    [InlineData("Cancelado")]
    [InlineData("Pendiente, Pagado")]
    public async Task Rechaza_un_estado_invalido_sin_guardar(string estado)
    {
        var excepcion = await Assert.ThrowsAsync<DominioException>(() =>
            _casoDeUso.EjecutarAsync(EscenarioPedidos.UsuarioA, SolicitudValida(estado: estado), default));

        Assert.Equal("El estado debe ser Pendiente, Pagado o Entregado.", excepcion.Message);
        Assert.Empty(_escenario.Pedidos.Pedidos);
        Assert.Equal(0, _escenario.UnitOfWork.GuardadoCount);
    }

    [Theory]
    [InlineData("0.01")]
    [InlineData("1")]
    [InlineData("10.5")]
    [InlineData("999999.99")]
    public async Task Acepta_montos_mayores_que_cero_con_hasta_dos_decimales(string monto)
    {
        var valor = decimal.Parse(monto, CultureInfo.InvariantCulture);

        var respuesta = await _casoDeUso.EjecutarAsync(
            EscenarioPedidos.UsuarioA,
            SolicitudValida(monto: valor),
            default);

        Assert.Equal(valor, respuesta.Monto);
        Assert.Equal(valor, Assert.Single(_escenario.Pedidos.Pedidos).Monto);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-0.01")]
    [InlineData("-100")]
    public async Task Rechaza_montos_menores_o_iguales_a_cero_sin_guardar(string monto)
    {
        var valor = decimal.Parse(monto, CultureInfo.InvariantCulture);

        var excepcion = await Assert.ThrowsAsync<DominioException>(() =>
            _casoDeUso.EjecutarAsync(EscenarioPedidos.UsuarioA, SolicitudValida(monto: valor), default));

        Assert.Equal("El monto debe ser mayor que cero.", excepcion.Message);
        Assert.Empty(_escenario.Pedidos.Pedidos);
        Assert.Equal(0, _escenario.UnitOfWork.GuardadoCount);
    }

    [Theory]
    [InlineData("0.001")]
    [InlineData("10.555")]
    [InlineData("1.999")]
    public async Task Rechaza_montos_con_mas_de_dos_decimales_sin_guardar(string monto)
    {
        var valor = decimal.Parse(monto, CultureInfo.InvariantCulture);

        var excepcion = await Assert.ThrowsAsync<DominioException>(() =>
            _casoDeUso.EjecutarAsync(EscenarioPedidos.UsuarioA, SolicitudValida(monto: valor), default));

        Assert.Equal("El monto no puede tener más de dos decimales.", excepcion.Message);
        Assert.Empty(_escenario.Pedidos.Pedidos);
        Assert.Equal(0, _escenario.UnitOfWork.GuardadoCount);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1234567")]
    [InlineData("1234567890123456")]
    [InlineData("abc12345")]
    [InlineData("5255#1234")]
    public async Task Rechaza_un_telefono_sin_codigo_de_pais_o_invalido_sin_guardar(string? telefono)
    {
        var excepcion = await Assert.ThrowsAsync<DominioException>(() =>
            _casoDeUso.EjecutarAsync(
                EscenarioPedidos.UsuarioA,
                SolicitudValida(telefono: telefono),
                default));

        Assert.Equal("El teléfono debe incluir el código de país y tener entre 8 y 15 dígitos.", excepcion.Message);
        Assert.Empty(_escenario.Pedidos.Pedidos);
        Assert.Equal(0, _escenario.UnitOfWork.GuardadoCount);
    }

    [Fact]
    public async Task Rechaza_una_fecha_de_entrega_por_defecto_sin_guardar()
    {
        var excepcion = await Assert.ThrowsAsync<DominioException>(() =>
            _casoDeUso.EjecutarAsync(EscenarioPedidos.UsuarioA, SolicitudValida(fechaEntrega: default(DateOnly)), default));

        Assert.Equal("La fecha de entrega es obligatoria.", excepcion.Message);
        Assert.Empty(_escenario.Pedidos.Pedidos);
        Assert.Equal(0, _escenario.UnitOfWork.GuardadoCount);
    }

    [Fact]
    public async Task Acepta_una_fecha_de_entrega_pasada()
    {
        var fechaPasada = new DateOnly(2020, 1, 15);

        var respuesta = await _casoDeUso.EjecutarAsync(
            EscenarioPedidos.UsuarioA,
            SolicitudValida(fechaEntrega: fechaPasada, estado: "Entregado"),
            default);

        Assert.Equal(fechaPasada, respuesta.FechaEntrega);
        Assert.Equal("Entregado", respuesta.Estado);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("A")]
    public async Task Rechaza_un_nombre_de_cliente_invalido_sin_guardar(string? cliente)
    {
        var excepcion = await Assert.ThrowsAsync<DominioException>(() =>
            _casoDeUso.EjecutarAsync(EscenarioPedidos.UsuarioA, SolicitudValida(cliente: cliente), default));

        Assert.Equal("El nombre del cliente debe tener entre 2 y 80 caracteres.", excepcion.Message);
        Assert.Empty(_escenario.Pedidos.Pedidos);
        Assert.Equal(0, _escenario.UnitOfWork.GuardadoCount);
    }

    [Fact]
    public async Task Rechaza_un_nombre_de_cliente_de_mas_de_80_caracteres_sin_guardar()
    {
        var excepcion = await Assert.ThrowsAsync<DominioException>(() =>
            _casoDeUso.EjecutarAsync(
                EscenarioPedidos.UsuarioA,
                SolicitudValida(cliente: new string('c', Pedido.LongitudMaximaCliente + 1)),
                default));

        Assert.Equal("El nombre del cliente debe tener entre 2 y 80 caracteres.", excepcion.Message);
        Assert.Empty(_escenario.Pedidos.Pedidos);
        Assert.Equal(0, _escenario.UnitOfWork.GuardadoCount);
    }

    [Fact]
    public async Task Rechaza_notas_de_mas_de_500_caracteres_sin_guardar()
    {
        var excepcion = await Assert.ThrowsAsync<DominioException>(() =>
            _casoDeUso.EjecutarAsync(
                EscenarioPedidos.UsuarioA,
                SolicitudValida(notas: new string('n', Pedido.LongitudMaximaNotas + 1)),
                default));

        Assert.Equal("Las notas no pueden superar 500 caracteres.", excepcion.Message);
        Assert.Empty(_escenario.Pedidos.Pedidos);
        Assert.Equal(0, _escenario.UnitOfWork.GuardadoCount);
    }

    [Fact]
    public async Task No_crea_pedidos_si_el_usuario_no_tiene_tienda()
    {
        var excepcion = await Assert.ThrowsAsync<NoEncontradoException>(() =>
            _casoDeUso.EjecutarAsync(EscenarioPedidos.UsuarioC, SolicitudValida(), default));

        Assert.Equal("Todavía no tienes una tienda configurada.", excepcion.Message);
        Assert.Empty(_escenario.Pedidos.Pedidos);
        Assert.Equal(0, _escenario.UnitOfWork.GuardadoCount);
    }

    [Fact]
    public async Task Asigna_cada_pedido_a_la_tienda_del_usuario_autenticado()
    {
        var pedidoA = await _casoDeUso.EjecutarAsync(EscenarioPedidos.UsuarioA, SolicitudValida(), default);
        var pedidoB = await _casoDeUso.EjecutarAsync(
            EscenarioPedidos.UsuarioB,
            SolicitudValida(cliente: "Cliente B", telefono: "+1 555 123 4567"),
            default);

        Assert.Equal(_escenario.TiendaA.Id, _escenario.Pedidos.Pedidos.Single(p => p.Id == pedidoA.Id).TiendaId);
        Assert.Equal(_escenario.TiendaB.Id, _escenario.Pedidos.Pedidos.Single(p => p.Id == pedidoB.Id).TiendaId);
        Assert.Equal(2, _escenario.UnitOfWork.GuardadoCount);
    }
}
