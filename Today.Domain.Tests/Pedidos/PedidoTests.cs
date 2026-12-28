using System.Globalization;
using Today.Domain.Excepciones;
using Today.Domain.Pedidos;

namespace Today.Domain.Tests.Pedidos;

public class PedidoTests
{
    private static readonly Guid TiendaId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly DateOnly FechaEntrega = new(2026, 12, 30);
    private static readonly DateTimeOffset CreadoEn = new(2026, 12, 28, 15, 0, 0, TimeSpan.Zero);

    private static Pedido CrearPedidoValido() =>
        Pedido.Crear(
            TiendaId,
            "María López",
            "+52 55 1234 5678",
            250.50m,
            EstadoPedido.Pendiente,
            FechaEntrega,
            "Entregar por la tarde",
            OrigenPedido.Manual,
            CreadoEn);

    private static Pedido CrearConMonto(decimal monto) =>
        Pedido.Crear(
            TiendaId,
            "María López",
            "+52 55 1234 5678",
            monto,
            EstadoPedido.Pendiente,
            FechaEntrega,
            null,
            OrigenPedido.Manual,
            CreadoEn);

    private static void AssertDatosOriginales(Pedido pedido)
    {
        Assert.Equal("María López", pedido.ClienteNombre);
        Assert.Equal("525512345678", pedido.Telefono.Valor);
        Assert.Equal(250.50m, pedido.Monto);
        Assert.Equal(FechaEntrega, pedido.FechaEntrega);
        Assert.Equal("Entregar por la tarde", pedido.Notas);
        Assert.Equal(EstadoPedido.Pendiente, pedido.Estado);
        Assert.Equal(OrigenPedido.Manual, pedido.Origen);
        Assert.Equal(CreadoEn, pedido.CreadoEn);
        Assert.Equal(TiendaId, pedido.TiendaId);
    }

    [Fact]
    public void Crear_guarda_los_datos_normalizados()
    {
        var pedido = Pedido.Crear(
            TiendaId,
            "  María López  ",
            "+52 (55) 1234-5678",
            250.50m,
            EstadoPedido.Pagado,
            FechaEntrega,
            "  Entregar por la tarde  ",
            OrigenPedido.Excel,
            CreadoEn);

        Assert.NotEqual(Guid.Empty, pedido.Id);
        Assert.Equal(TiendaId, pedido.TiendaId);
        Assert.Equal("María López", pedido.ClienteNombre);
        Assert.Equal("525512345678", pedido.Telefono.Valor);
        Assert.Equal(250.50m, pedido.Monto);
        Assert.Equal(EstadoPedido.Pagado, pedido.Estado);
        Assert.Equal(FechaEntrega, pedido.FechaEntrega);
        Assert.Equal("Entregar por la tarde", pedido.Notas);
        Assert.Equal(OrigenPedido.Excel, pedido.Origen);
        Assert.Equal(CreadoEn, pedido.CreadoEn);
        Assert.Null(pedido.EliminadoEn);
        Assert.False(pedido.EstaEliminado);
    }

    [Theory]
    [InlineData("0.01")]
    [InlineData("1")]
    [InlineData("10.5")]
    [InlineData("10.500")]
    [InlineData("199.99")]
    [InlineData("999999.99")]
    public void Acepta_montos_mayores_que_cero_con_hasta_dos_decimales(string monto)
    {
        var valor = decimal.Parse(monto, CultureInfo.InvariantCulture);

        var pedido = CrearConMonto(valor);

        Assert.Equal(valor, pedido.Monto);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-0.01")]
    [InlineData("-100")]
    public void Rechaza_montos_menores_o_iguales_a_cero(string monto)
    {
        var valor = decimal.Parse(monto, CultureInfo.InvariantCulture);

        var excepcion = Assert.Throws<DominioException>(() => CrearConMonto(valor));

        Assert.Equal("El monto debe ser mayor que cero.", excepcion.Message);
    }

    [Theory]
    [InlineData("0.001")]
    [InlineData("10.555")]
    [InlineData("1.999")]
    public void Rechaza_montos_con_mas_de_dos_decimales(string monto)
    {
        var valor = decimal.Parse(monto, CultureInfo.InvariantCulture);

        var excepcion = Assert.Throws<DominioException>(() => CrearConMonto(valor));

        Assert.Equal("El monto no puede tener más de dos decimales.", excepcion.Message);
    }

    [Fact]
    public void Acepta_el_nombre_del_cliente_en_el_limite_minimo()
    {
        var pedido = Pedido.Crear(
            TiendaId, "AB", "+52 55 1234 5678", 10m, EstadoPedido.Pendiente, FechaEntrega, null, OrigenPedido.Manual, CreadoEn);

        Assert.Equal("AB", pedido.ClienteNombre);
    }

    [Fact]
    public void Acepta_el_nombre_del_cliente_en_el_limite_maximo()
    {
        var nombre = new string('c', Pedido.LongitudMaximaCliente);

        var pedido = Pedido.Crear(
            TiendaId, nombre, "+52 55 1234 5678", 10m, EstadoPedido.Pendiente, FechaEntrega, null, OrigenPedido.Manual, CreadoEn);

        Assert.Equal(nombre, pedido.ClienteNombre);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("A")]
    public void Rechaza_un_nombre_de_cliente_invalido(string? clienteNombre)
    {
        var excepcion = Assert.Throws<DominioException>(() =>
            Pedido.Crear(
                TiendaId, clienteNombre, "+52 55 1234 5678", 10m, EstadoPedido.Pendiente, FechaEntrega, null, OrigenPedido.Manual, CreadoEn));

        Assert.Equal("El nombre del cliente debe tener entre 2 y 80 caracteres.", excepcion.Message);
    }

    [Fact]
    public void Rechaza_un_nombre_de_cliente_demasiado_largo()
    {
        var nombre = new string('c', Pedido.LongitudMaximaCliente + 1);

        var excepcion = Assert.Throws<DominioException>(() =>
            Pedido.Crear(
                TiendaId, nombre, "+52 55 1234 5678", 10m, EstadoPedido.Pendiente, FechaEntrega, null, OrigenPedido.Manual, CreadoEn));

        Assert.Equal("El nombre del cliente debe tener entre 2 y 80 caracteres.", excepcion.Message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1234567")]
    [InlineData("1234567890123456")]
    [InlineData("abc12345")]
    [InlineData("5255#1234")]
    public void Rechaza_un_telefono_invalido(string? telefono)
    {
        var excepcion = Assert.Throws<DominioException>(() =>
            Pedido.Crear(
                TiendaId, "María López", telefono, 10m, EstadoPedido.Pendiente, FechaEntrega, null, OrigenPedido.Manual, CreadoEn));

        Assert.Equal("El teléfono debe incluir el código de país y tener entre 8 y 15 dígitos.", excepcion.Message);
    }

    [Fact]
    public void Rechaza_la_fecha_de_entrega_por_defecto()
    {
        var excepcion = Assert.Throws<DominioException>(() =>
            Pedido.Crear(
                TiendaId, "María López", "+52 55 1234 5678", 10m, EstadoPedido.Pendiente, default, null, OrigenPedido.Manual, CreadoEn));

        Assert.Equal("La fecha de entrega es obligatoria.", excepcion.Message);
    }

    [Fact]
    public void Acepta_una_fecha_de_entrega_pasada()
    {
        var fechaPasada = new DateOnly(2020, 1, 15);

        var pedido = Pedido.Crear(
            TiendaId, "María López", "+52 55 1234 5678", 10m, EstadoPedido.Entregado, fechaPasada, null, OrigenPedido.Excel, CreadoEn);

        Assert.Equal(fechaPasada, pedido.FechaEntrega);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Crear_guarda_notas_vacias_como_null(string? notas)
    {
        var pedido = Pedido.Crear(
            TiendaId, "María López", "+52 55 1234 5678", 10m, EstadoPedido.Pendiente, FechaEntrega, notas, OrigenPedido.Manual, CreadoEn);

        Assert.Null(pedido.Notas);
    }

    [Fact]
    public void Acepta_notas_en_el_limite_maximo()
    {
        var notas = new string('n', Pedido.LongitudMaximaNotas);

        var pedido = Pedido.Crear(
            TiendaId, "María López", "+52 55 1234 5678", 10m, EstadoPedido.Pendiente, FechaEntrega, notas, OrigenPedido.Manual, CreadoEn);

        Assert.Equal(notas, pedido.Notas);
    }

    [Fact]
    public void Rechaza_notas_demasiado_largas()
    {
        var notas = new string('n', Pedido.LongitudMaximaNotas + 1);

        var excepcion = Assert.Throws<DominioException>(() =>
            Pedido.Crear(
                TiendaId, "María López", "+52 55 1234 5678", 10m, EstadoPedido.Pendiente, FechaEntrega, notas, OrigenPedido.Manual, CreadoEn));

        Assert.Equal("Las notas no pueden superar 500 caracteres.", excepcion.Message);
    }

    [Fact]
    public void Rechaza_una_tienda_vacia()
    {
        var excepcion = Assert.Throws<DominioException>(() =>
            Pedido.Crear(
                Guid.Empty, "María López", "+52 55 1234 5678", 10m, EstadoPedido.Pendiente, FechaEntrega, null, OrigenPedido.Manual, CreadoEn));

        Assert.Equal("El pedido debe pertenecer a una tienda.", excepcion.Message);
    }

    [Fact]
    public void Rechaza_un_estado_fuera_del_enum()
    {
        var excepcion = Assert.Throws<DominioException>(() =>
            Pedido.Crear(
                TiendaId, "María López", "+52 55 1234 5678", 10m, (EstadoPedido)99, FechaEntrega, null, OrigenPedido.Manual, CreadoEn));

        Assert.Equal("El estado del pedido no es válido.", excepcion.Message);
    }

    [Fact]
    public void Rechaza_un_origen_fuera_del_enum()
    {
        var excepcion = Assert.Throws<DominioException>(() =>
            Pedido.Crear(
                TiendaId, "María López", "+52 55 1234 5678", 10m, EstadoPedido.Pendiente, FechaEntrega, null, (OrigenPedido)99, CreadoEn));

        Assert.Equal("El origen del pedido no es válido.", excepcion.Message);
    }

    [Fact]
    public void ActualizarDatos_actualiza_los_campos_editables()
    {
        var pedido = CrearPedidoValido();
        var id = pedido.Id;
        var fechaNueva = new DateOnly(2027, 1, 5);

        pedido.ActualizarDatos("  Carlos Ruiz  ", "+1 (555) 123-4567", 99.99m, fechaNueva, "  Nueva nota  ");

        Assert.Equal(id, pedido.Id);
        Assert.Equal("Carlos Ruiz", pedido.ClienteNombre);
        Assert.Equal("15551234567", pedido.Telefono.Valor);
        Assert.Equal(99.99m, pedido.Monto);
        Assert.Equal(fechaNueva, pedido.FechaEntrega);
        Assert.Equal("Nueva nota", pedido.Notas);
        Assert.Equal(EstadoPedido.Pendiente, pedido.Estado);
        Assert.Equal(OrigenPedido.Manual, pedido.Origen);
        Assert.Equal(CreadoEn, pedido.CreadoEn);
        Assert.Equal(TiendaId, pedido.TiendaId);
    }

    [Fact]
    public void ActualizarDatos_permite_quitar_las_notas()
    {
        var pedido = CrearPedidoValido();

        pedido.ActualizarDatos("María López", "+52 55 1234 5678", 250.50m, FechaEntrega, "   ");

        Assert.Null(pedido.Notas);
    }

    [Fact]
    public void ActualizarDatos_no_modifica_nada_si_el_monto_es_invalido()
    {
        var pedido = CrearPedidoValido();

        Assert.Throws<DominioException>(() =>
            pedido.ActualizarDatos("Carlos Ruiz", "+1 (555) 123-4567", 0m, new DateOnly(2027, 1, 5), "Nueva nota"));

        AssertDatosOriginales(pedido);
    }

    [Fact]
    public void ActualizarDatos_no_modifica_nada_si_el_telefono_es_invalido()
    {
        var pedido = CrearPedidoValido();

        Assert.Throws<DominioException>(() =>
            pedido.ActualizarDatos("Carlos Ruiz", "abc12345", 99.99m, new DateOnly(2027, 1, 5), "Nueva nota"));

        AssertDatosOriginales(pedido);
    }

    [Fact]
    public void ActualizarDatos_no_modifica_nada_si_la_fecha_es_invalida()
    {
        var pedido = CrearPedidoValido();

        Assert.Throws<DominioException>(() =>
            pedido.ActualizarDatos("Carlos Ruiz", "+1 (555) 123-4567", 99.99m, default, "Nueva nota"));

        AssertDatosOriginales(pedido);
    }

    [Fact]
    public void ActualizarDatos_lanza_si_el_pedido_esta_eliminado()
    {
        var pedido = CrearPedidoValido();
        pedido.Eliminar(new DateTimeOffset(2026, 12, 29, 9, 0, 0, TimeSpan.Zero));

        var excepcion = Assert.Throws<DominioException>(() =>
            pedido.ActualizarDatos("Carlos Ruiz", "+1 (555) 123-4567", 99.99m, new DateOnly(2027, 1, 5), "Nueva nota"));

        Assert.Equal("No se puede modificar un pedido eliminado.", excepcion.Message);
        AssertDatosOriginales(pedido);
    }

    [Fact]
    public void CambiarEstado_actualiza_el_estado_y_devuelve_el_historial()
    {
        var pedido = CrearPedidoValido();
        var fecha = new DateTimeOffset(2026, 12, 29, 10, 30, 0, TimeSpan.Zero);

        var historial = pedido.CambiarEstado(EstadoPedido.Pagado, fecha);

        Assert.Equal(EstadoPedido.Pagado, pedido.Estado);
        Assert.NotNull(historial);
        Assert.NotEqual(Guid.Empty, historial.Id);
        Assert.Equal(pedido.Id, historial.PedidoId);
        Assert.Equal(EstadoPedido.Pendiente, historial.EstadoAnterior);
        Assert.Equal(EstadoPedido.Pagado, historial.EstadoNuevo);
        Assert.Equal(fecha, historial.Fecha);
    }

    [Fact]
    public void CambiarEstado_al_mismo_estado_no_hace_cambios_ni_devuelve_historial()
    {
        var pedido = CrearPedidoValido();

        var historial = pedido.CambiarEstado(EstadoPedido.Pendiente, new DateTimeOffset(2026, 12, 29, 10, 30, 0, TimeSpan.Zero));

        Assert.Null(historial);
        Assert.Equal(EstadoPedido.Pendiente, pedido.Estado);
    }

    [Theory]
    [InlineData(EstadoPedido.Pendiente, EstadoPedido.Pagado)]
    [InlineData(EstadoPedido.Pendiente, EstadoPedido.Entregado)]
    [InlineData(EstadoPedido.Pagado, EstadoPedido.Pendiente)]
    [InlineData(EstadoPedido.Pagado, EstadoPedido.Entregado)]
    [InlineData(EstadoPedido.Entregado, EstadoPedido.Pendiente)]
    [InlineData(EstadoPedido.Entregado, EstadoPedido.Pagado)]
    public void CambiarEstado_permite_transiciones_libres_entre_los_tres_estados(
        EstadoPedido estadoInicial, EstadoPedido estadoNuevo)
    {
        var pedido = Pedido.Crear(
            TiendaId, "María López", "+52 55 1234 5678", 250.50m, estadoInicial, FechaEntrega, null, OrigenPedido.Manual, CreadoEn);

        var historial = pedido.CambiarEstado(estadoNuevo, new DateTimeOffset(2026, 12, 29, 10, 30, 0, TimeSpan.Zero));

        Assert.Equal(estadoNuevo, pedido.Estado);
        Assert.NotNull(historial);
        Assert.Equal(estadoInicial, historial.EstadoAnterior);
        Assert.Equal(estadoNuevo, historial.EstadoNuevo);
    }

    [Fact]
    public void CambiarEstado_rechaza_un_estado_invalido_sin_modificar_el_pedido()
    {
        var pedido = CrearPedidoValido();

        var excepcion = Assert.Throws<DominioException>(() =>
            pedido.CambiarEstado((EstadoPedido)99, new DateTimeOffset(2026, 12, 29, 10, 30, 0, TimeSpan.Zero)));

        Assert.Equal("El estado del pedido no es válido.", excepcion.Message);
        Assert.Equal(EstadoPedido.Pendiente, pedido.Estado);
    }

    [Fact]
    public void CambiarEstado_lanza_si_el_pedido_esta_eliminado()
    {
        var pedido = CrearPedidoValido();
        pedido.Eliminar(new DateTimeOffset(2026, 12, 29, 9, 0, 0, TimeSpan.Zero));

        var excepcion = Assert.Throws<DominioException>(() =>
            pedido.CambiarEstado(EstadoPedido.Pagado, new DateTimeOffset(2026, 12, 29, 10, 30, 0, TimeSpan.Zero)));

        Assert.Equal("No se puede modificar un pedido eliminado.", excepcion.Message);
        Assert.Equal(EstadoPedido.Pendiente, pedido.Estado);
    }

    [Fact]
    public void Eliminar_marca_el_pedido_y_conserva_la_primera_fecha()
    {
        var pedido = CrearPedidoValido();
        var primera = new DateTimeOffset(2026, 12, 29, 9, 0, 0, TimeSpan.Zero);

        pedido.Eliminar(primera);

        Assert.True(pedido.EstaEliminado);
        Assert.Equal(primera, pedido.EliminadoEn);

        pedido.Eliminar(primera.AddHours(2));

        Assert.Equal(primera, pedido.EliminadoEn);
    }
}
