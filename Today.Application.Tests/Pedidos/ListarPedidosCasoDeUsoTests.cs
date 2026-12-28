using Today.Application.Excepciones;
using Today.Application.Pedidos;
using Today.Application.Pedidos.ListarPedidos;
using Today.Domain.Excepciones;
using Today.Domain.Pedidos;

namespace Today.Application.Tests.Pedidos;

public class ListarPedidosCasoDeUsoTests
{
    private static readonly DateOnly Dia28 = new(2026, 12, 28);
    private static readonly DateOnly Dia29 = new(2026, 12, 29);
    private static readonly DateOnly Dia30 = new(2026, 12, 30);
    private static readonly DateOnly Dia31 = new(2026, 12, 31);

    private readonly EscenarioPedidos _escenario = new();
    private readonly ListarPedidosCasoDeUso _casoDeUso;
    private readonly Pedido _p1;
    private readonly Pedido _p2;
    private readonly Pedido _p3;
    private readonly Pedido _p4;
    private readonly Pedido _eliminado;
    private readonly Pedido _ajeno;

    public ListarPedidosCasoDeUsoTests()
    {
        _casoDeUso = new ListarPedidosCasoDeUso(_escenario.Tiendas, _escenario.Pedidos);

        _p1 = _escenario.AgregarPedido(
            _escenario.TiendaA,
            cliente: "Ana Pérez",
            telefono: "+52 55 1111 1111",
            monto: 100m,
            estado: EstadoPedido.Pendiente,
            fechaEntrega: Dia28,
            notas: null,
            origen: OrigenPedido.Manual,
            creadoEn: new DateTimeOffset(2026, 12, 28, 8, 0, 0, TimeSpan.Zero));

        _p2 = _escenario.AgregarPedido(
            _escenario.TiendaA,
            cliente: "Carlos Gómez",
            telefono: "+52 55 2222 2222",
            monto: 200m,
            estado: EstadoPedido.Pagado,
            fechaEntrega: Dia29,
            notas: "Pagar al recibir",
            origen: OrigenPedido.Excel,
            creadoEn: new DateTimeOffset(2026, 12, 28, 9, 0, 0, TimeSpan.Zero));

        _p3 = _escenario.AgregarPedido(
            _escenario.TiendaA,
            cliente: "María López",
            telefono: "+52 55 3333 3333",
            monto: 300m,
            estado: EstadoPedido.Entregado,
            fechaEntrega: Dia30,
            notas: null,
            origen: OrigenPedido.Manual,
            creadoEn: new DateTimeOffset(2026, 12, 28, 10, 0, 0, TimeSpan.Zero));

        _p4 = _escenario.AgregarPedido(
            _escenario.TiendaA,
            cliente: "José Núñez",
            telefono: "+1 555 444 5555",
            monto: 400m,
            estado: EstadoPedido.Pendiente,
            fechaEntrega: Dia31,
            notas: "Entregar en la oficina",
            origen: OrigenPedido.Excel,
            creadoEn: new DateTimeOffset(2026, 12, 28, 11, 0, 0, TimeSpan.Zero));

        _eliminado = _escenario.AgregarPedido(
            _escenario.TiendaA,
            cliente: "Pedro Eliminado",
            telefono: "+52 55 6666 6666",
            monto: 500m,
            estado: EstadoPedido.Pendiente,
            fechaEntrega: Dia28,
            notas: null,
            origen: OrigenPedido.Manual,
            creadoEn: new DateTimeOffset(2026, 12, 28, 12, 0, 0, TimeSpan.Zero));
        _eliminado.Eliminar(new DateTimeOffset(2026, 12, 28, 13, 0, 0, TimeSpan.Zero));

        _ajeno = _escenario.AgregarPedido(
            _escenario.TiendaB,
            cliente: "Cliente Ajeno",
            telefono: "+1 555 999 0000",
            monto: 900m,
            estado: EstadoPedido.Pendiente,
            fechaEntrega: Dia28,
            notas: null,
            origen: OrigenPedido.Manual,
            creadoEn: new DateTimeOffset(2026, 12, 28, 14, 0, 0, TimeSpan.Zero));
    }

    private static Guid[] Ids(ListaPedidosRespuesta respuesta) =>
        respuesta.Pedidos.Select(p => p.Id).ToArray();

    private static string[] Clientes(ListaPedidosRespuesta respuesta) =>
        respuesta.Pedidos.Select(p => p.Cliente).ToArray();

    [Fact]
    public async Task Lista_solo_los_pedidos_no_eliminados_de_la_tienda_con_paginacion_por_defecto()
    {
        var respuesta = await _casoDeUso.EjecutarAsync(
            EscenarioPedidos.UsuarioA, new ListarPedidosSolicitud(), default);

        Assert.Equal(new[] { _p4.Id, _p3.Id, _p2.Id, _p1.Id }, Ids(respuesta));
        Assert.Equal(1, respuesta.Pagina);
        Assert.Equal(20, respuesta.TamanoPagina);
        Assert.Equal(4, respuesta.Total);
        Assert.Equal(1, respuesta.TotalPaginas);

        Assert.Equal(_escenario.TiendaA.Id, _escenario.Pedidos.UltimaTiendaId);
        Assert.Equal(1, _escenario.Pedidos.UltimaPagina);
        Assert.Equal(20, _escenario.Pedidos.UltimoTamanoPagina);
        var filtros = _escenario.Pedidos.UltimosFiltros!;
        Assert.Null(filtros.Estado);
        Assert.Null(filtros.Desde);
        Assert.Null(filtros.Hasta);
        Assert.Null(filtros.Texto);
    }

    [Fact]
    public async Task Devuelve_los_campos_del_pedido_en_la_lista()
    {
        var respuesta = await _casoDeUso.EjecutarAsync(
            EscenarioPedidos.UsuarioA, new ListarPedidosSolicitud(Texto: "carlos"), default);

        var pedido = Assert.Single(respuesta.Pedidos);
        Assert.Equal(_p2.Id, pedido.Id);
        Assert.Equal("Carlos Gómez", pedido.Cliente);
        Assert.Equal("525522222222", pedido.Telefono);
        Assert.Equal(200m, pedido.Monto);
        Assert.Equal("Pagado", pedido.Estado);
        Assert.Equal(Dia29, pedido.FechaEntrega);
        Assert.Equal("Pagar al recibir", pedido.Notas);
        Assert.Equal("Excel", pedido.Origen);
        Assert.Equal(new DateTimeOffset(2026, 12, 28, 9, 0, 0, TimeSpan.Zero), pedido.CreadoEn);
    }

    [Fact]
    public async Task Ordena_por_fecha_de_creacion_descendente()
    {
        var masReciente = _escenario.AgregarPedido(
            _escenario.TiendaA,
            cliente: "Cliente Reciente",
            telefono: "+52 55 7777 7777",
            estado: EstadoPedido.Pagado,
            fechaEntrega: Dia28,
            creadoEn: new DateTimeOffset(2026, 12, 28, 15, 0, 0, TimeSpan.Zero));
        var intermedio = _escenario.AgregarPedido(
            _escenario.TiendaA,
            cliente: "Cliente Intermedio",
            telefono: "+52 55 8888 8888",
            estado: EstadoPedido.Pagado,
            fechaEntrega: Dia28,
            creadoEn: new DateTimeOffset(2026, 12, 28, 11, 30, 0, TimeSpan.Zero));

        var respuesta = await _casoDeUso.EjecutarAsync(
            EscenarioPedidos.UsuarioA, new ListarPedidosSolicitud(), default);

        Assert.Equal(
            new[] { masReciente.Id, intermedio.Id, _p4.Id, _p3.Id, _p2.Id, _p1.Id },
            Ids(respuesta));
        Assert.Equal(6, respuesta.Total);
    }

    [Fact]
    public async Task Filtra_por_estado_Pendiente()
    {
        var respuesta = await _casoDeUso.EjecutarAsync(
            EscenarioPedidos.UsuarioA, new ListarPedidosSolicitud(Estado: "Pendiente"), default);

        Assert.Equal(new[] { "José Núñez", "Ana Pérez" }, Clientes(respuesta));
        Assert.Equal(2, respuesta.Total);
        Assert.Equal(EstadoPedido.Pendiente, _escenario.Pedidos.UltimosFiltros!.Estado);
    }

    [Fact]
    public async Task Filtra_por_estado_Pagado_y_recorta_espacios()
    {
        var respuesta = await _casoDeUso.EjecutarAsync(
            EscenarioPedidos.UsuarioA, new ListarPedidosSolicitud(Estado: "  Pagado  "), default);

        Assert.Equal(new[] { "Carlos Gómez" }, Clientes(respuesta));
        Assert.Equal(EstadoPedido.Pagado, _escenario.Pedidos.UltimosFiltros!.Estado);
    }

    [Fact]
    public async Task Filtra_por_estado_Entregado()
    {
        var respuesta = await _casoDeUso.EjecutarAsync(
            EscenarioPedidos.UsuarioA, new ListarPedidosSolicitud(Estado: "Entregado"), default);

        Assert.Equal(new[] { "María López" }, Clientes(respuesta));
        Assert.Equal(EstadoPedido.Entregado, _escenario.Pedidos.UltimosFiltros!.Estado);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Todos")]
    [InlineData("todos")]
    [InlineData("  TODOS  ")]
    public async Task Estado_Todos_o_vacio_no_filtra_por_estado(string? estado)
    {
        var respuesta = await _casoDeUso.EjecutarAsync(
            EscenarioPedidos.UsuarioA, new ListarPedidosSolicitud(Estado: estado), default);

        Assert.Equal(new[] { _p4.Id, _p3.Id, _p2.Id, _p1.Id }, Ids(respuesta));
        Assert.Equal(4, respuesta.Total);
        Assert.Null(_escenario.Pedidos.UltimosFiltros!.Estado);
    }

    [Theory]
    [InlineData("pendiente")]
    [InlineData("PAGADO")]
    [InlineData("1")]
    [InlineData("2")]
    [InlineData("Cancelado")]
    [InlineData("Pendiente, Pagado")]
    public async Task Rechaza_un_estado_de_filtro_invalido_sin_consultar(string estado)
    {
        var excepcion = await Assert.ThrowsAsync<DominioException>(() =>
            _casoDeUso.EjecutarAsync(
                EscenarioPedidos.UsuarioA, new ListarPedidosSolicitud(Estado: estado), default));

        Assert.Equal("El estado debe ser Pendiente, Pagado o Entregado.", excepcion.Message);
        Assert.Equal(0, _escenario.Pedidos.ListarLlamadas);
    }

    [Fact]
    public async Task Filtra_por_rango_de_fechas_de_entrega_inclusivo()
    {
        var respuesta = await _casoDeUso.EjecutarAsync(
            EscenarioPedidos.UsuarioA, new ListarPedidosSolicitud(Desde: Dia29, Hasta: Dia30), default);

        Assert.Equal(new[] { _p3.Id, _p2.Id }, Ids(respuesta));
        Assert.Equal(2, respuesta.Total);
        Assert.Equal(Dia29, _escenario.Pedidos.UltimosFiltros!.Desde);
        Assert.Equal(Dia30, _escenario.Pedidos.UltimosFiltros!.Hasta);
    }

    [Fact]
    public async Task Filtra_solo_con_fecha_desde()
    {
        var respuesta = await _casoDeUso.EjecutarAsync(
            EscenarioPedidos.UsuarioA, new ListarPedidosSolicitud(Desde: Dia30), default);

        Assert.Equal(new[] { _p4.Id, _p3.Id }, Ids(respuesta));
        Assert.Equal(2, respuesta.Total);
    }

    [Fact]
    public async Task Filtra_solo_con_fecha_hasta_incluyendo_el_dia_limite()
    {
        var respuesta = await _casoDeUso.EjecutarAsync(
            EscenarioPedidos.UsuarioA, new ListarPedidosSolicitud(Hasta: Dia28), default);

        Assert.Equal(new[] { _p1.Id }, Ids(respuesta));
        Assert.Equal(1, respuesta.Total);
    }

    [Fact]
    public async Task Acepta_desde_igual_a_hasta()
    {
        var respuesta = await _casoDeUso.EjecutarAsync(
            EscenarioPedidos.UsuarioA, new ListarPedidosSolicitud(Desde: Dia29, Hasta: Dia29), default);

        Assert.Equal(new[] { _p2.Id }, Ids(respuesta));
    }

    [Fact]
    public async Task Rechaza_un_rango_de_fechas_invertido_sin_consultar()
    {
        var excepcion = await Assert.ThrowsAsync<DominioException>(() =>
            _casoDeUso.EjecutarAsync(
                EscenarioPedidos.UsuarioA,
                new ListarPedidosSolicitud(Desde: Dia30, Hasta: Dia29),
                default));

        Assert.Equal("La fecha 'desde' no puede ser posterior a la fecha 'hasta'.", excepcion.Message);
        Assert.Equal(0, _escenario.Pedidos.ListarLlamadas);
    }

    [Theory]
    [InlineData("maria", "María López")]
    [InlineData("MARIA", "María López")]
    [InlineData("María", "María López")]
    [InlineData("nunez", "José Núñez")]
    [InlineData("NÚÑEZ", "José Núñez")]
    [InlineData("  ana  ", "Ana Pérez")]
    [InlineData("perez", "Ana Pérez")]
    public async Task Busca_por_nombre_sin_distinguir_mayusculas_ni_acentos(string texto, string clienteEsperado)
    {
        var respuesta = await _casoDeUso.EjecutarAsync(
            EscenarioPedidos.UsuarioA, new ListarPedidosSolicitud(Texto: texto), default);

        var pedido = Assert.Single(respuesta.Pedidos);
        Assert.Equal(clienteEsperado, pedido.Cliente);
        Assert.Equal(1, respuesta.Total);
        Assert.Equal(1, respuesta.TotalPaginas);
    }

    [Theory]
    [InlineData("3333", "María López")]
    [InlineData("2222", "Carlos Gómez")]
    [InlineData("555444", "José Núñez")]
    public async Task Busca_por_telefono(string texto, string clienteEsperado)
    {
        var respuesta = await _casoDeUso.EjecutarAsync(
            EscenarioPedidos.UsuarioA, new ListarPedidosSolicitud(Texto: texto), default);

        var pedido = Assert.Single(respuesta.Pedidos);
        Assert.Equal(clienteEsperado, pedido.Cliente);
    }

    [Fact]
    public async Task Recorta_el_texto_de_busqueda_y_lo_convierte_en_nulo_si_esta_vacio()
    {
        await _casoDeUso.EjecutarAsync(
            EscenarioPedidos.UsuarioA, new ListarPedidosSolicitud(Texto: "  ana  "), default);
        Assert.Equal("ana", _escenario.Pedidos.UltimosFiltros!.Texto);

        await _casoDeUso.EjecutarAsync(
            EscenarioPedidos.UsuarioA, new ListarPedidosSolicitud(Texto: "   "), default);
        Assert.Null(_escenario.Pedidos.UltimosFiltros!.Texto);
    }

    [Fact]
    public async Task Acepta_busqueda_de_hasta_100_caracteres_y_rechaza_mas_largos()
    {
        var limite = new string('x', ListarPedidosCasoDeUso.LongitudMaximaTexto);

        var respuesta = await _casoDeUso.EjecutarAsync(
            EscenarioPedidos.UsuarioA, new ListarPedidosSolicitud(Texto: limite), default);

        Assert.Empty(respuesta.Pedidos);
        Assert.Equal(limite, _escenario.Pedidos.UltimosFiltros!.Texto);

        var excepcion = await Assert.ThrowsAsync<DominioException>(() =>
            _casoDeUso.EjecutarAsync(
                EscenarioPedidos.UsuarioA, new ListarPedidosSolicitud(Texto: limite + "x"), default));

        Assert.Equal("La búsqueda no puede superar 100 caracteres.", excepcion.Message);
        Assert.Equal(1, _escenario.Pedidos.ListarLlamadas);
    }

    [Fact]
    public async Task Combina_estado_rango_de_fechas_y_texto()
    {
        var respuesta = await _casoDeUso.EjecutarAsync(
            EscenarioPedidos.UsuarioA,
            new ListarPedidosSolicitud("Pendiente", Dia29, Dia31, "jose"),
            default);

        var pedido = Assert.Single(respuesta.Pedidos);
        Assert.Equal(_p4.Id, pedido.Id);
        Assert.Equal(1, respuesta.Total);

        var filtros = _escenario.Pedidos.UltimosFiltros!;
        Assert.Equal(EstadoPedido.Pendiente, filtros.Estado);
        Assert.Equal(Dia29, filtros.Desde);
        Assert.Equal(Dia31, filtros.Hasta);
        Assert.Equal("jose", filtros.Texto);
    }

    [Fact]
    public async Task Devuelve_lista_vacia_cuando_la_combinacion_no_tiene_coincidencias()
    {
        var respuesta = await _casoDeUso.EjecutarAsync(
            EscenarioPedidos.UsuarioA,
            new ListarPedidosSolicitud("Pagado", Dia29, Dia31, "ana"),
            default);

        Assert.Empty(respuesta.Pedidos);
        Assert.Equal(0, respuesta.Total);
        Assert.Equal(0, respuesta.TotalPaginas);
        Assert.Equal(1, respuesta.Pagina);
        Assert.Equal(20, respuesta.TamanoPagina);
    }

    [Fact]
    public async Task Pagina_los_resultados_y_calcula_el_total_de_paginas()
    {
        var pagina1 = await _casoDeUso.EjecutarAsync(
            EscenarioPedidos.UsuarioA, new ListarPedidosSolicitud(Pagina: 1, TamanoPagina: 2), default);

        Assert.Equal(new[] { _p4.Id, _p3.Id }, Ids(pagina1));
        Assert.Equal(1, pagina1.Pagina);
        Assert.Equal(2, pagina1.TamanoPagina);
        Assert.Equal(4, pagina1.Total);
        Assert.Equal(2, pagina1.TotalPaginas);
        Assert.Equal(1, _escenario.Pedidos.UltimaPagina);
        Assert.Equal(2, _escenario.Pedidos.UltimoTamanoPagina);

        var pagina2 = await _casoDeUso.EjecutarAsync(
            EscenarioPedidos.UsuarioA, new ListarPedidosSolicitud(Pagina: 2, TamanoPagina: 2), default);

        Assert.Equal(new[] { _p2.Id, _p1.Id }, Ids(pagina2));
        Assert.Equal(2, pagina2.Pagina);
        Assert.Equal(2, pagina2.TotalPaginas);

        var pagina3 = await _casoDeUso.EjecutarAsync(
            EscenarioPedidos.UsuarioA, new ListarPedidosSolicitud(Pagina: 3, TamanoPagina: 2), default);

        Assert.Empty(pagina3.Pedidos);
        Assert.Equal(4, pagina3.Total);
        Assert.Equal(2, pagina3.TotalPaginas);
    }

    [Fact]
    public async Task Pagina_sobre_resultados_filtrados()
    {
        var pagina1 = await _casoDeUso.EjecutarAsync(
            EscenarioPedidos.UsuarioA,
            new ListarPedidosSolicitud(Estado: "Pendiente", Pagina: 1, TamanoPagina: 1),
            default);

        Assert.Equal(new[] { _p4.Id }, Ids(pagina1));
        Assert.Equal(2, pagina1.Total);
        Assert.Equal(2, pagina1.TotalPaginas);

        var pagina2 = await _casoDeUso.EjecutarAsync(
            EscenarioPedidos.UsuarioA,
            new ListarPedidosSolicitud(Estado: "Pendiente", Pagina: 2, TamanoPagina: 1),
            default);

        Assert.Equal(new[] { _p1.Id }, Ids(pagina2));
        Assert.Equal(2, pagina2.TotalPaginas);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(100)]
    public async Task Acepta_tamanos_de_pagina_en_los_limites(int tamano)
    {
        var respuesta = await _casoDeUso.EjecutarAsync(
            EscenarioPedidos.UsuarioA, new ListarPedidosSolicitud(TamanoPagina: tamano), default);

        Assert.Equal(tamano, respuesta.TamanoPagina);
        Assert.Equal(4, respuesta.Total);
        Assert.Equal(tamano == 1 ? 4 : 1, respuesta.TotalPaginas);
        Assert.Equal(tamano == 1 ? 1 : 4, respuesta.Pedidos.Count);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Rechaza_una_pagina_menor_que_uno_sin_consultar(int pagina)
    {
        var excepcion = await Assert.ThrowsAsync<DominioException>(() =>
            _casoDeUso.EjecutarAsync(
                EscenarioPedidos.UsuarioA, new ListarPedidosSolicitud(Pagina: pagina), default));

        Assert.Equal("La página debe ser mayor o igual a 1.", excepcion.Message);
        Assert.Equal(0, _escenario.Pedidos.ListarLlamadas);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    [InlineData(101)]
    public async Task Rechaza_un_tamano_de_pagina_fuera_de_rango_sin_consultar(int tamano)
    {
        var excepcion = await Assert.ThrowsAsync<DominioException>(() =>
            _casoDeUso.EjecutarAsync(
                EscenarioPedidos.UsuarioA, new ListarPedidosSolicitud(TamanoPagina: tamano), default));

        Assert.Equal("El tamaño de página debe estar entre 1 y 100.", excepcion.Message);
        Assert.Equal(0, _escenario.Pedidos.ListarLlamadas);
    }

    [Fact]
    public async Task No_lista_pedidos_si_el_usuario_no_tiene_tienda()
    {
        var excepcion = await Assert.ThrowsAsync<NoEncontradoException>(() =>
            _casoDeUso.EjecutarAsync(EscenarioPedidos.UsuarioC, new ListarPedidosSolicitud(), default));

        Assert.Equal("Todavía no tienes una tienda configurada.", excepcion.Message);
        Assert.Equal(0, _escenario.Pedidos.ListarLlamadas);
    }

    [Fact]
    public async Task Cada_usuario_lista_solo_los_pedidos_de_su_tienda()
    {
        var respuesta = await _casoDeUso.EjecutarAsync(
            EscenarioPedidos.UsuarioB, new ListarPedidosSolicitud(), default);

        var pedido = Assert.Single(respuesta.Pedidos);
        Assert.Equal(_ajeno.Id, pedido.Id);
        Assert.Equal(1, respuesta.Total);
        Assert.Equal(_escenario.TiendaB.Id, _escenario.Pedidos.UltimaTiendaId);
    }
}
