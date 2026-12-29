using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Today.Application.Abstracciones;
using Today.Application.Cobros;
using Today.Domain.Pedidos;
using Today.Domain.Tiendas;
using Today.Domain.Usuarios;
using Today.Infrastructure.Persistence;

namespace Today.API.Tests;

public class PedidoRepositoryTests
{
    private static readonly DateTimeOffset Base = new(2026, 12, 28, 8, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Dia28 = new(2026, 12, 28);
    private static readonly DateOnly Dia29 = new(2026, 12, 29);
    private static readonly DateOnly Dia30 = new(2026, 12, 30);
    private static readonly DateOnly Dia31 = new(2026, 12, 31);

    private sealed record Escenario(
        Tienda TiendaA,
        Tienda TiendaB,
        Pedido P1,
        Pedido P2,
        Pedido P3,
        Pedido P4,
        Pedido Eliminado,
        Pedido Ajeno);

    private static async Task<Tienda> SembrarTiendaAsync(ApiFactory factory, string email, string nombre = "Boutique Luna")
    {
        using var scope = factory.Services.CreateScope();
        var contexto = scope.ServiceProvider.GetRequiredService<TodayDbContext>();

        var usuario = Usuario.Crear("Ana Pérez", email, "HASH", Base);
        contexto.Usuarios.Add(usuario);

        var tienda = Tienda.Crear(usuario.Id, nombre, Moneda.MXN, "+52 55 1234 5678", "Ropa");
        contexto.Tiendas.Add(tienda);

        await contexto.SaveChangesAsync();
        return tienda;
    }

    private static async Task<Pedido> AgregarPedidoAsync(
        ApiFactory factory,
        Guid tiendaId,
        string cliente = "María López",
        string telefono = "+52 55 1234 5678",
        decimal monto = 250.50m,
        EstadoPedido estado = EstadoPedido.Pendiente,
        DateOnly? fechaEntrega = null,
        string? notas = "Entregar por la tarde",
        OrigenPedido origen = OrigenPedido.Manual,
        DateTimeOffset? creadoEn = null)
    {
        using var scope = factory.Services.CreateScope();
        var repositorio = scope.ServiceProvider.GetRequiredService<IPedidoRepository>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        var pedido = Pedido.Crear(
            tiendaId,
            cliente,
            telefono,
            monto,
            estado,
            fechaEntrega ?? Dia30,
            notas,
            origen,
            creadoEn ?? Base);

        await repositorio.AgregarAsync(pedido, default);
        await unitOfWork.GuardarCambiosAsync(default);
        return pedido;
    }

    private static async Task EliminarPedidoAsync(ApiFactory factory, Guid pedidoId)
    {
        using var scope = factory.Services.CreateScope();
        var contexto = scope.ServiceProvider.GetRequiredService<TodayDbContext>();

        var pedido = await contexto.Pedidos.SingleAsync(p => p.Id == pedidoId);
        pedido.Eliminar(Base.AddHours(5));
        await contexto.SaveChangesAsync();
    }

    private static async Task AgregarHistorialAsync(ApiFactory factory, HistorialEstadoPedido historial)
    {
        using var scope = factory.Services.CreateScope();
        var repositorio = scope.ServiceProvider.GetRequiredService<IPedidoRepository>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        await repositorio.AgregarHistorialAsync(historial, default);
        await unitOfWork.GuardarCambiosAsync(default);
    }

    private static async Task<Escenario> SembrarEscenarioAsync(ApiFactory factory)
    {
        var tiendaA = await SembrarTiendaAsync(factory, "ana@ejemplo.com", "Tienda A");
        var tiendaB = await SembrarTiendaAsync(factory, "bruno@ejemplo.com", "Tienda B");

        var p1 = await AgregarPedidoAsync(
            factory, tiendaA.Id, cliente: "Ana Pérez", telefono: "+52 55 1111 1111", monto: 100m,
            estado: EstadoPedido.Pendiente, fechaEntrega: Dia28, notas: null, origen: OrigenPedido.Manual,
            creadoEn: Base.AddHours(0));

        var p2 = await AgregarPedidoAsync(
            factory, tiendaA.Id, cliente: "Carlos Gómez", telefono: "+52 55 2222 2222", monto: 200m,
            estado: EstadoPedido.Pagado, fechaEntrega: Dia29, notas: "Pagar al recibir", origen: OrigenPedido.Excel,
            creadoEn: Base.AddHours(1));

        var p3 = await AgregarPedidoAsync(
            factory, tiendaA.Id, cliente: "María López", telefono: "+52 55 3333 3333", monto: 300m,
            estado: EstadoPedido.Entregado, fechaEntrega: Dia30, notas: null, origen: OrigenPedido.Manual,
            creadoEn: Base.AddHours(2));

        var p4 = await AgregarPedidoAsync(
            factory, tiendaA.Id, cliente: "José Núñez", telefono: "+1 555 444 5555", monto: 400m,
            estado: EstadoPedido.Pendiente, fechaEntrega: Dia31, notas: "Entregar en la oficina", origen: OrigenPedido.Excel,
            creadoEn: Base.AddHours(3));

        var eliminado = await AgregarPedidoAsync(
            factory, tiendaA.Id, cliente: "Pedro Eliminado", telefono: "+52 55 6666 6666", monto: 500m,
            estado: EstadoPedido.Pendiente, fechaEntrega: Dia28, notas: null, origen: OrigenPedido.Manual,
            creadoEn: Base.AddHours(4));
        await EliminarPedidoAsync(factory, eliminado.Id);

        var ajeno = await AgregarPedidoAsync(
            factory, tiendaB.Id, cliente: "Cliente Ajeno", telefono: "+1 555 999 0000", monto: 900m,
            estado: EstadoPedido.Pendiente, fechaEntrega: Dia28, notas: null, origen: OrigenPedido.Manual,
            creadoEn: Base.AddHours(6));

        return new Escenario(tiendaA, tiendaB, p1, p2, p3, p4, eliminado, ajeno);
    }

    private static async Task<(IReadOnlyList<Pedido> Pedidos, int Total)> ListarAsync(
        ApiFactory factory,
        Guid tiendaId,
        FiltrosPedido filtros,
        int pagina = 1,
        int tamanoPagina = 20)
    {
        using var scope = factory.Services.CreateScope();
        var repositorio = scope.ServiceProvider.GetRequiredService<IPedidoRepository>();
        return await repositorio.ListarAsync(tiendaId, filtros, pagina, tamanoPagina, default);
    }

    private static FiltrosPedido SinFiltros =>
        new(Estado: null, Desde: null, Hasta: null, Texto: null);

    private static Guid[] Ids(IReadOnlyList<Pedido> pedidos) =>
        pedidos.Select(p => p.Id).ToArray();

    [Fact]
    public async Task Agregar_y_obtener_por_id_persiste_todos_los_campos_normalizados()
    {
        using var factory = new ApiFactory();
        var tienda = await SembrarTiendaAsync(factory, "ana@ejemplo.com");

        var creado = await AgregarPedidoAsync(
            factory,
            tienda.Id,
            cliente: "María López",
            telefono: "+52 (55) 1234-5678",
            monto: 1234.56m,
            estado: EstadoPedido.Pagado,
            fechaEntrega: new DateOnly(2026, 12, 31),
            notas: "Entregar por la tarde",
            origen: OrigenPedido.Excel,
            creadoEn: Base.AddHours(2));

        using var scope = factory.Services.CreateScope();
        var repositorio = scope.ServiceProvider.GetRequiredService<IPedidoRepository>();
        var leido = await repositorio.ObtenerPorIdAsync(tienda.Id, creado.Id, default);

        Assert.NotNull(leido);
        Assert.Equal(creado.Id, leido.Id);
        Assert.Equal(tienda.Id, leido.TiendaId);
        Assert.Equal("María López", leido.ClienteNombre);
        Assert.Equal("525512345678", leido.Telefono.Valor);
        Assert.Equal(1234.56m, leido.Monto);
        Assert.Equal(EstadoPedido.Pagado, leido.Estado);
        Assert.Equal(new DateOnly(2026, 12, 31), leido.FechaEntrega);
        Assert.Equal("Entregar por la tarde", leido.Notas);
        Assert.Equal(OrigenPedido.Excel, leido.Origen);
        Assert.Equal(Base.AddHours(2), leido.CreadoEn);
        Assert.Null(leido.EliminadoEn);
        Assert.False(leido.EstaEliminado);
    }

    [Fact]
    public async Task Obtener_por_id_respeta_la_tienda_y_excluye_eliminados_e_inexistentes()
    {
        using var factory = new ApiFactory();
        var tiendaA = await SembrarTiendaAsync(factory, "a@ejemplo.com", "Tienda A");
        var tiendaB = await SembrarTiendaAsync(factory, "b@ejemplo.com", "Tienda B");
        var pedidoA = await AgregarPedidoAsync(factory, tiendaA.Id);
        var pedidoB = await AgregarPedidoAsync(factory, tiendaB.Id, cliente: "Cliente B");
        var eliminado = await AgregarPedidoAsync(factory, tiendaA.Id, cliente: "Pedido Eliminado");
        await EliminarPedidoAsync(factory, eliminado.Id);

        using var scope = factory.Services.CreateScope();
        var repositorio = scope.ServiceProvider.GetRequiredService<IPedidoRepository>();

        Assert.NotNull(await repositorio.ObtenerPorIdAsync(tiendaA.Id, pedidoA.Id, default));
        Assert.Null(await repositorio.ObtenerPorIdAsync(tiendaA.Id, pedidoB.Id, default));
        Assert.Null(await repositorio.ObtenerPorIdAsync(tiendaB.Id, pedidoA.Id, default));
        Assert.Null(await repositorio.ObtenerPorIdAsync(tiendaA.Id, eliminado.Id, default));
        Assert.Null(await repositorio.ObtenerPorIdAsync(tiendaA.Id, Guid.NewGuid(), default));
    }

    [Fact]
    public async Task Listar_omite_eliminados_y_de_otra_tienda_y_ordena_por_creacion_descendente()
    {
        using var factory = new ApiFactory();
        var escenario = await SembrarEscenarioAsync(factory);

        var (pedidos, total) = await ListarAsync(factory, escenario.TiendaA.Id, SinFiltros);

        Assert.Equal(new[] { escenario.P4.Id, escenario.P3.Id, escenario.P2.Id, escenario.P1.Id }, Ids(pedidos));
        Assert.Equal(4, total);
        Assert.DoesNotContain(pedidos, p => p.Id == escenario.Eliminado.Id || p.Id == escenario.Ajeno.Id);
    }

    [Fact]
    public async Task Listar_pagina_en_base_de_datos_sin_texto()
    {
        using var factory = new ApiFactory();
        var escenario = await SembrarEscenarioAsync(factory);

        var (pagina1, total1) = await ListarAsync(factory, escenario.TiendaA.Id, SinFiltros, pagina: 1, tamanoPagina: 2);
        Assert.Equal(new[] { escenario.P4.Id, escenario.P3.Id }, Ids(pagina1));
        Assert.Equal(4, total1);

        var (pagina2, total2) = await ListarAsync(factory, escenario.TiendaA.Id, SinFiltros, pagina: 2, tamanoPagina: 2);
        Assert.Equal(new[] { escenario.P2.Id, escenario.P1.Id }, Ids(pagina2));
        Assert.Equal(4, total2);

        var (pagina3, total3) = await ListarAsync(factory, escenario.TiendaA.Id, SinFiltros, pagina: 3, tamanoPagina: 2);
        Assert.Empty(pagina3);
        Assert.Equal(4, total3);
    }

    [Fact]
    public async Task Listar_filtra_por_estado()
    {
        using var factory = new ApiFactory();
        var escenario = await SembrarEscenarioAsync(factory);

        var (pendientes, totalPendientes) = await ListarAsync(
            factory, escenario.TiendaA.Id, new FiltrosPedido(EstadoPedido.Pendiente, null, null, null));
        Assert.Equal(new[] { escenario.P4.Id, escenario.P1.Id }, Ids(pendientes));
        Assert.Equal(2, totalPendientes);

        var (pagados, totalPagados) = await ListarAsync(
            factory, escenario.TiendaA.Id, new FiltrosPedido(EstadoPedido.Pagado, null, null, null));
        Assert.Equal(escenario.P2.Id, Assert.Single(pagados).Id);
        Assert.Equal(1, totalPagados);

        var (entregados, totalEntregados) = await ListarAsync(
            factory, escenario.TiendaA.Id, new FiltrosPedido(EstadoPedido.Entregado, null, null, null));
        Assert.Equal(escenario.P3.Id, Assert.Single(entregados).Id);
        Assert.Equal(1, totalEntregados);
    }

    [Fact]
    public async Task Listar_filtra_por_rango_de_fechas_de_entrega_inclusivo()
    {
        using var factory = new ApiFactory();
        var escenario = await SembrarEscenarioAsync(factory);

        var (enRango, total) = await ListarAsync(
            factory, escenario.TiendaA.Id, new FiltrosPedido(null, Dia29, Dia30, null));
        Assert.Equal(new[] { escenario.P3.Id, escenario.P2.Id }, Ids(enRango));
        Assert.Equal(2, total);

        var (desde, totalDesde) = await ListarAsync(
            factory, escenario.TiendaA.Id, new FiltrosPedido(null, Dia30, null, null));
        Assert.Equal(new[] { escenario.P4.Id, escenario.P3.Id }, Ids(desde));
        Assert.Equal(2, totalDesde);

        var (hasta, totalHasta) = await ListarAsync(
            factory, escenario.TiendaA.Id, new FiltrosPedido(null, null, Dia28, null));
        Assert.Equal(escenario.P1.Id, Assert.Single(hasta).Id);
        Assert.Equal(1, totalHasta);
    }

    [Theory]
    [InlineData("maria", "María López")]
    [InlineData("MARIA", "María López")]
    [InlineData("María", "María López")]
    [InlineData("nunez", "José Núñez")]
    [InlineData("NÚÑEZ", "José Núñez")]
    [InlineData("perez", "Ana Pérez")]
    [InlineData("  ana  ", "Ana Pérez")]
    public async Task Listar_busca_por_nombre_sin_distinguir_mayusculas_ni_acentos(string texto, string clienteEsperado)
    {
        using var factory = new ApiFactory();
        var escenario = await SembrarEscenarioAsync(factory);

        var (pedidos, total) = await ListarAsync(
            factory, escenario.TiendaA.Id, new FiltrosPedido(null, null, null, texto));

        var pedido = Assert.Single(pedidos);
        Assert.Equal(clienteEsperado, pedido.ClienteNombre);
        Assert.Equal(1, total);
    }

    [Theory]
    [InlineData("3333", "María López")]
    [InlineData("+52 55 3333 3333", "María López")]
    [InlineData("2222", "Carlos Gómez")]
    [InlineData("+1 (555) 444-5555", "José Núñez")]
    [InlineData("555444", "José Núñez")]
    public async Task Listar_busca_por_telefono_aunque_se_escriba_con_separadores(string texto, string clienteEsperado)
    {
        using var factory = new ApiFactory();
        var escenario = await SembrarEscenarioAsync(factory);

        var (pedidos, total) = await ListarAsync(
            factory, escenario.TiendaA.Id, new FiltrosPedido(null, null, null, texto));

        var pedido = Assert.Single(pedidos);
        Assert.Equal(clienteEsperado, pedido.ClienteNombre);
        Assert.Equal(1, total);
    }

    [Fact]
    public async Task Listar_combina_estado_rango_y_texto()
    {
        using var factory = new ApiFactory();
        var escenario = await SembrarEscenarioAsync(factory);

        var (coincidencias, total) = await ListarAsync(
            factory, escenario.TiendaA.Id, new FiltrosPedido(EstadoPedido.Pendiente, Dia29, Dia31, "jose"));
        Assert.Equal(escenario.P4.Id, Assert.Single(coincidencias).Id);
        Assert.Equal(1, total);

        var (sinCoincidencias, totalVacio) = await ListarAsync(
            factory, escenario.TiendaA.Id, new FiltrosPedido(EstadoPedido.Pagado, Dia29, Dia31, "ana"));
        Assert.Empty(sinCoincidencias);
        Assert.Equal(0, totalVacio);
    }

    [Fact]
    public async Task Listar_pagina_resultados_cuando_hay_filtro_de_texto()
    {
        using var factory = new ApiFactory();
        var tienda = await SembrarTiendaAsync(factory, "ana@ejemplo.com");

        var antigua = await AgregarPedidoAsync(factory, tienda.Id, cliente: "Ana Antigua", telefono: "+52 55 1000 0001", creadoEn: Base.AddHours(1));
        var media = await AgregarPedidoAsync(factory, tienda.Id, cliente: "Ana Media", telefono: "+52 55 1000 0002", creadoEn: Base.AddHours(2));
        var reciente = await AgregarPedidoAsync(factory, tienda.Id, cliente: "Ana Reciente", telefono: "+52 55 1000 0003", creadoEn: Base.AddHours(3));
        await AgregarPedidoAsync(factory, tienda.Id, cliente: "María López", telefono: "+52 55 1000 0004", creadoEn: Base.AddHours(4));

        var filtros = new FiltrosPedido(null, null, null, "ana");

        var (pagina1, total1) = await ListarAsync(factory, tienda.Id, filtros, pagina: 1, tamanoPagina: 2);
        Assert.Equal(new[] { reciente.Id, media.Id }, Ids(pagina1));
        Assert.Equal(3, total1);

        var (pagina2, total2) = await ListarAsync(factory, tienda.Id, filtros, pagina: 2, tamanoPagina: 2);
        Assert.Equal(antigua.Id, Assert.Single(pagina2).Id);
        Assert.Equal(3, total2);

        var (pagina3, total3) = await ListarAsync(factory, tienda.Id, filtros, pagina: 3, tamanoPagina: 2);
        Assert.Empty(pagina3);
        Assert.Equal(3, total3);
    }

    [Fact]
    public async Task Listar_con_texto_sin_coincidencias_devuelve_lista_vacia()
    {
        using var factory = new ApiFactory();
        var escenario = await SembrarEscenarioAsync(factory);

        var (pedidos, total) = await ListarAsync(
            factory, escenario.TiendaA.Id, new FiltrosPedido(null, null, null, "zzzz"));

        Assert.Empty(pedidos);
        Assert.Equal(0, total);
    }

    [Fact]
    public async Task Listar_historial_devuelve_solo_el_del_pedido_ordenado_por_fecha()
    {
        using var factory = new ApiFactory();
        var tienda = await SembrarTiendaAsync(factory, "ana@ejemplo.com");
        var pedido = await AgregarPedidoAsync(factory, tienda.Id);
        var otroPedido = await AgregarPedidoAsync(factory, tienda.Id, cliente: "Otro Cliente");

        var segundo = HistorialEstadoPedido.Crear(
            pedido.Id, EstadoPedido.Pagado, EstadoPedido.Entregado, Base.AddHours(2));
        var primero = HistorialEstadoPedido.Crear(
            pedido.Id, EstadoPedido.Pendiente, EstadoPedido.Pagado, Base.AddHours(1));
        var ajeno = HistorialEstadoPedido.Crear(
            otroPedido.Id, EstadoPedido.Pendiente, EstadoPedido.Pagado, Base.AddHours(1.5));

        // Se guardan en desorden para comprobar el orden ascendente por fecha.
        await AgregarHistorialAsync(factory, segundo);
        await AgregarHistorialAsync(factory, ajeno);
        await AgregarHistorialAsync(factory, primero);

        using var scope = factory.Services.CreateScope();
        var repositorio = scope.ServiceProvider.GetRequiredService<IPedidoRepository>();
        var historial = await repositorio.ListarHistorialAsync(pedido.Id, default);

        Assert.Equal(new[] { primero.Id, segundo.Id }, historial.Select(h => h.Id).ToArray());
        Assert.Equal(pedido.Id, historial[0].PedidoId);
        Assert.Equal(EstadoPedido.Pendiente, historial[0].EstadoAnterior);
        Assert.Equal(EstadoPedido.Pagado, historial[0].EstadoNuevo);
        Assert.Equal(Base.AddHours(1), historial[0].Fecha);
        Assert.Equal(EstadoPedido.Pagado, historial[1].EstadoAnterior);
        Assert.Equal(EstadoPedido.Entregado, historial[1].EstadoNuevo);
        Assert.Equal(Base.AddHours(2), historial[1].Fecha);
    }

    [Fact]
    public async Task Listar_historial_de_un_pedido_sin_cambios_devuelve_lista_vacia()
    {
        using var factory = new ApiFactory();
        var tienda = await SembrarTiendaAsync(factory, "ana@ejemplo.com");
        var pedido = await AgregarPedidoAsync(factory, tienda.Id);

        using var scope = factory.Services.CreateScope();
        var repositorio = scope.ServiceProvider.GetRequiredService<IPedidoRepository>();
        var historial = await repositorio.ListarHistorialAsync(pedido.Id, default);

        Assert.Empty(historial);
    }

    [Fact]
    public async Task Eliminar_oculta_el_pedido_pero_conserva_su_historial()
    {
        using var factory = new ApiFactory();
        var tienda = await SembrarTiendaAsync(factory, "ana@ejemplo.com");
        var pedido = await AgregarPedidoAsync(factory, tienda.Id);
        var cambio = HistorialEstadoPedido.Crear(
            pedido.Id, EstadoPedido.Pendiente, EstadoPedido.Pagado, Base.AddHours(1));
        await AgregarHistorialAsync(factory, cambio);
        await EliminarPedidoAsync(factory, pedido.Id);

        using var scope = factory.Services.CreateScope();
        var repositorio = scope.ServiceProvider.GetRequiredService<IPedidoRepository>();

        Assert.Null(await repositorio.ObtenerPorIdAsync(tienda.Id, pedido.Id, default));
        var conservado = Assert.Single(await repositorio.ListarHistorialAsync(pedido.Id, default));
        Assert.Equal(cambio.Id, conservado.Id);
        Assert.Equal(EstadoPedido.Pagado, conservado.EstadoNuevo);
    }

    [Fact]
    public async Task Obtener_resumen_de_pendientes_suma_y_cuenta_solo_la_tienda_y_estado_correctos()
    {
        using var factory = new ApiFactory();
        var escenario = await SembrarEscenarioAsync(factory);

        using var scope = factory.Services.CreateScope();
        var repositorio = scope.ServiceProvider.GetRequiredService<IPedidoRepository>();
        var resumen = await repositorio.ObtenerResumenPendientesAsync(escenario.TiendaA.Id, default);

        Assert.Equal(500m, resumen.Total);
        Assert.Equal(2, resumen.Cantidad);
    }

    [Fact]
    public async Task Listar_pendientes_ordena_por_antiguedad_y_por_entrega()
    {
        using var factory = new ApiFactory();
        var escenario = await SembrarEscenarioAsync(factory);

        using var scope = factory.Services.CreateScope();
        var repositorio = scope.ServiceProvider.GetRequiredService<IPedidoRepository>();

        var porAntiguedad = await repositorio.ListarPendientesAsync(
            escenario.TiendaA.Id,
            OrdenCobrosPendientes.Antiguedad,
            default);
        var porEntrega = await repositorio.ListarPendientesAsync(
            escenario.TiendaA.Id,
            OrdenCobrosPendientes.Entrega,
            default);

        Assert.Equal(new[] { escenario.P1.Id, escenario.P4.Id }, Ids(porAntiguedad));
        Assert.Equal(new[] { escenario.P1.Id, escenario.P4.Id }, Ids(porEntrega));
        Assert.DoesNotContain(escenario.Eliminado.Id, porAntiguedad.Select(p => p.Id));
        Assert.DoesNotContain(escenario.Ajeno.Id, porAntiguedad.Select(p => p.Id));
    }
}
