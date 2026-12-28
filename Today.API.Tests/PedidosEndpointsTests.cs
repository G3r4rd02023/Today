using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace Today.API.Tests;

public class PedidosEndpointsTests
{
    private const string Contrasena = "Secreta123";

    private sealed record SesionDto(string Token, DateTimeOffset ExpiraEn, Guid UsuarioId, string Nombre, string Email);

    private sealed record TiendaDto(Guid Id, string Nombre, string Moneda, string TelefonoWhatsapp, string? Rubro);

    private sealed record PedidoDto(
        Guid Id,
        string Cliente,
        string Telefono,
        decimal Monto,
        string Estado,
        DateOnly FechaEntrega,
        string? Notas,
        string Origen,
        DateTimeOffset CreadoEn);

    private sealed record HistorialDto(Guid Id, string EstadoAnterior, string EstadoNuevo, DateTimeOffset Fecha);

    private sealed record PedidoDetalleDto(
        Guid Id,
        string Cliente,
        string Telefono,
        decimal Monto,
        string Estado,
        DateOnly FechaEntrega,
        string? Notas,
        string Origen,
        DateTimeOffset CreadoEn,
        List<HistorialDto> Historial);

    private sealed record ListaDto(List<PedidoDto> Pedidos, int Pagina, int TamanoPagina, int Total, int TotalPaginas);

    private static async Task<SesionDto> RegistrarAsync(HttpClient cliente, string email)
    {
        var respuesta = await cliente.PostAsJsonAsync(
            "/api/auth/registro",
            new { nombre = "Ana Pérez", email, contrasena = Contrasena });
        respuesta.EnsureSuccessStatusCode();
        return (await respuesta.Content.ReadFromJsonAsync<SesionDto>())!;
    }

    private static async Task<HttpClient> RegistrarseAsync(ApiFactory factory, string email)
    {
        var sesion = await RegistrarAsync(factory.CreateClient(), email);
        var cliente = factory.CreateClient();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sesion.Token);
        return cliente;
    }

    private static object Tienda(string moneda = "MXN") =>
        new { nombre = "Boutique Luna", moneda, telefonoWhatsapp = "+52 55 1234 5678", rubro = "Ropa" };

    private static async Task CrearTiendaAsync(HttpClient cliente)
    {
        var respuesta = await cliente.PostAsJsonAsync("/api/tiendas", Tienda());
        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
    }

    private static object Pedido(
        string cliente = "María López",
        string telefono = "+52 55 1234 5678",
        decimal monto = 250.50m,
        string? fechaEntrega = "2026-12-30",
        string? notas = "Entregar por la tarde",
        string? estado = null)
    {
        return new { cliente, telefono, monto, fechaEntrega, notas, estado };
    }

    private static async Task<PedidoDto> CrearPedidoAsync(HttpClient cliente, object? cuerpo = null)
    {
        var respuesta = await cliente.PostAsJsonAsync("/api/pedidos", cuerpo ?? Pedido());
        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        return (await respuesta.Content.ReadFromJsonAsync<PedidoDto>())!;
    }

    private static async Task<string?> DetalleAsync(HttpResponseMessage respuesta)
    {
        var problema = await respuesta.Content.ReadFromJsonAsync<JsonNode>();
        return problema?["detail"]?.GetValue<string>();
    }

    private static async Task<ListaDto> ListarAsync(HttpClient cliente, string query = "")
    {
        var respuesta = await cliente.GetAsync($"/api/pedidos{query}");
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        return (await respuesta.Content.ReadFromJsonAsync<ListaDto>())!;
    }

    [Fact]
    public async Task Sin_token_los_endpoints_de_pedidos_devuelven_401()
    {
        using var factory = new ApiFactory();
        var cliente = factory.CreateClient();
        var id = Guid.NewGuid();

        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.GetAsync("/api/pedidos")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.PostAsJsonAsync("/api/pedidos", Pedido())).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.GetAsync($"/api/pedidos/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.PutAsJsonAsync($"/api/pedidos/{id}", Pedido())).StatusCode);
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await cliente.PatchAsJsonAsync($"/api/pedidos/{id}/estado", new { estado = "Pagado" })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.DeleteAsync($"/api/pedidos/{id}")).StatusCode);
    }

    [Fact]
    public async Task Crear_devuelve_201_con_ubicacion_y_datos_normalizados()
    {
        using var factory = new ApiFactory();
        var cliente = await RegistrarseAsync(factory, "ana@ejemplo.com");
        await CrearTiendaAsync(cliente);

        var respuesta = await cliente.PostAsJsonAsync(
            "/api/pedidos",
            Pedido(cliente: "  María López  ", telefono: "+52 (55) 1234-5678", notas: "  Entregar por la tarde  "));

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var creado = await respuesta.Content.ReadFromJsonAsync<PedidoDto>();
        Assert.NotNull(creado);
        Assert.Equal($"/api/pedidos/{creado.Id}", respuesta.Headers.Location?.AbsolutePath);
        Assert.Equal("María López", creado.Cliente);
        Assert.Equal("525512345678", creado.Telefono);
        Assert.Equal(250.50m, creado.Monto);
        Assert.Equal("Pendiente", creado.Estado);
        Assert.Equal(new DateOnly(2026, 12, 30), creado.FechaEntrega);
        Assert.Equal("Entregar por la tarde", creado.Notas);
        Assert.Equal("Manual", creado.Origen);
    }

    [Fact]
    public async Task Crear_sin_tienda_devuelve_404_con_el_motivo()
    {
        using var factory = new ApiFactory();
        var cliente = await RegistrarseAsync(factory, "ana@ejemplo.com");

        var respuesta = await cliente.PostAsJsonAsync("/api/pedidos", Pedido());

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
        Assert.Equal("Todavía no tienes una tienda configurada.", await DetalleAsync(respuesta));
        Assert.Equal(HttpStatusCode.NotFound, (await cliente.GetAsync("/api/pedidos")).StatusCode);
    }

    [Theory]
    [InlineData("A", "+52 55 1234 5678", 250.50, "2026-12-30", "El nombre del cliente debe tener entre 2 y 80 caracteres.")]
    [InlineData("María López", "1234567", 250.50, "2026-12-30", "El teléfono")]
    [InlineData("María López", "+52 55 1234 5678", 0, "2026-12-30", "El monto debe ser mayor que cero.")]
    [InlineData("María López", "+52 55 1234 5678", 10.555, "2026-12-30", "más de dos decimales")]
    [InlineData("María López", "+52 55 1234 5678", 250.50, "0001-01-01", "La fecha de entrega es obligatoria.")]
    public async Task Crear_con_datos_invalidos_devuelve_400_sin_guardar(
        string cliente, string telefono, decimal monto, string fechaEntrega, string motivoEsperado)
    {
        using var factory = new ApiFactory();
        var http = await RegistrarseAsync(factory, "ana@ejemplo.com");
        await CrearTiendaAsync(http);

        var respuesta = await http.PostAsJsonAsync("/api/pedidos", Pedido(cliente, telefono, monto, fechaEntrega));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Contains(motivoEsperado, await DetalleAsync(respuesta));
        Assert.Empty((await ListarAsync(http)).Pedidos);
    }

    [Fact]
    public async Task Crear_con_un_estado_que_no_existe_devuelve_400_sin_guardar()
    {
        using var factory = new ApiFactory();
        var cliente = await RegistrarseAsync(factory, "ana@ejemplo.com");
        await CrearTiendaAsync(cliente);

        var respuesta = await cliente.PostAsJsonAsync("/api/pedidos", Pedido(estado: "pendiente"));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Equal("El estado debe ser Pendiente, Pagado o Entregado.", await DetalleAsync(respuesta));
        Assert.Empty((await ListarAsync(cliente)).Pedidos);
    }

    [Fact]
    public async Task Crear_sin_estado_usa_pendiente_y_con_estado_valido_lo_respeta()
    {
        using var factory = new ApiFactory();
        var cliente = await RegistrarseAsync(factory, "ana@ejemplo.com");
        await CrearTiendaAsync(cliente);

        var sinEstado = await CrearPedidoAsync(cliente, Pedido(estado: "   "));
        var pagado = await CrearPedidoAsync(cliente, Pedido(cliente: "Carlos Gómez", estado: "Pagado"));

        Assert.Equal("Pendiente", sinEstado.Estado);
        Assert.Equal("Pagado", pagado.Estado);
    }

    [Fact]
    public async Task Obtener_devuelve_el_detalle_con_su_historial()
    {
        using var factory = new ApiFactory();
        var cliente = await RegistrarseAsync(factory, "ana@ejemplo.com");
        await CrearTiendaAsync(cliente);
        var pedido = await CrearPedidoAsync(cliente);
        await cliente.PatchAsJsonAsync($"/api/pedidos/{pedido.Id}/estado", new { estado = "Pagado" });
        await cliente.PatchAsJsonAsync($"/api/pedidos/{pedido.Id}/estado", new { estado = "Entregado" });

        var respuesta = await cliente.GetAsync($"/api/pedidos/{pedido.Id}");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var detalle = await respuesta.Content.ReadFromJsonAsync<PedidoDetalleDto>();
        Assert.NotNull(detalle);
        Assert.Equal(pedido.Id, detalle.Id);
        Assert.Equal("Entregado", detalle.Estado);
        Assert.Equal(2, detalle.Historial.Count);
        Assert.Equal("Pendiente", detalle.Historial[0].EstadoAnterior);
        Assert.Equal("Pagado", detalle.Historial[0].EstadoNuevo);
        Assert.Equal("Pagado", detalle.Historial[1].EstadoAnterior);
        Assert.Equal("Entregado", detalle.Historial[1].EstadoNuevo);
    }

    [Fact]
    public async Task Obtener_un_pedido_inexistente_o_de_otra_tienda_devuelve_404()
    {
        using var factory = new ApiFactory();
        var clienteA = await RegistrarseAsync(factory, "ana@ejemplo.com");
        await CrearTiendaAsync(clienteA);
        var pedidoA = await CrearPedidoAsync(clienteA);

        var clienteB = await RegistrarseAsync(factory, "bruno@ejemplo.com");
        await CrearTiendaAsync(clienteB);

        var deOtra = await clienteB.GetAsync($"/api/pedidos/{pedidoA.Id}");
        var inexistente = await clienteA.GetAsync($"/api/pedidos/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, deOtra.StatusCode);
        Assert.Equal("El pedido no existe.", await DetalleAsync(deOtra));
        Assert.Equal(HttpStatusCode.NotFound, inexistente.StatusCode);
    }

    [Fact]
    public async Task Actualizar_cambia_los_datos_y_conserva_el_estado()
    {
        using var factory = new ApiFactory();
        var cliente = await RegistrarseAsync(factory, "ana@ejemplo.com");
        await CrearTiendaAsync(cliente);
        var pedido = await CrearPedidoAsync(cliente, Pedido(estado: "Pagado"));

        var respuesta = await cliente.PutAsJsonAsync(
            $"/api/pedidos/{pedido.Id}",
            new { cliente = "Carlos Gómez", telefono = "+1 (555) 123-4567", monto = 99.99m, fechaEntrega = "2027-01-05", notas = "" });

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var actualizado = await respuesta.Content.ReadFromJsonAsync<PedidoDto>();
        Assert.NotNull(actualizado);
        Assert.Equal("Carlos Gómez", actualizado.Cliente);
        Assert.Equal("15551234567", actualizado.Telefono);
        Assert.Equal(99.99m, actualizado.Monto);
        Assert.Equal(new DateOnly(2027, 1, 5), actualizado.FechaEntrega);
        Assert.Null(actualizado.Notas);
        Assert.Equal("Pagado", actualizado.Estado);
        Assert.Equal(pedido.CreadoEn, actualizado.CreadoEn);
    }

    [Fact]
    public async Task Actualizar_con_datos_invalidos_devuelve_400_y_conserva_el_pedido()
    {
        using var factory = new ApiFactory();
        var cliente = await RegistrarseAsync(factory, "ana@ejemplo.com");
        await CrearTiendaAsync(cliente);
        var pedido = await CrearPedidoAsync(cliente);

        var respuesta = await cliente.PutAsJsonAsync(
            $"/api/pedidos/{pedido.Id}",
            new { cliente = "Carlos Gómez", telefono = "+1 555 123 4567", monto = -5, fechaEntrega = "2027-01-05", notas = "" });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Contains("El monto debe ser mayor que cero.", await DetalleAsync(respuesta));
        var sigue = (await ListarAsync(cliente)).Pedidos.Single();
        Assert.Equal("María López", sigue.Cliente);
        Assert.Equal(250.50m, sigue.Monto);
    }

    [Fact]
    public async Task Actualizar_un_pedido_de_otra_tienda_devuelve_404()
    {
        using var factory = new ApiFactory();
        var clienteA = await RegistrarseAsync(factory, "ana@ejemplo.com");
        await CrearTiendaAsync(clienteA);
        var pedidoA = await CrearPedidoAsync(clienteA);

        var clienteB = await RegistrarseAsync(factory, "bruno@ejemplo.com");
        await CrearTiendaAsync(clienteB);

        var respuesta = await clienteB.PutAsJsonAsync(
            $"/api/pedidos/{pedidoA.Id}",
            new { cliente = "Intruso", telefono = "+1 555 123 4567", monto = 1, fechaEntrega = "2027-01-05", notas = "" });

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
        Assert.Equal("María López", (await ListarAsync(clienteA)).Pedidos.Single().Cliente);
    }

    [Fact]
    public async Task Cambiar_estado_devuelve_200_y_registra_historial()
    {
        using var factory = new ApiFactory();
        var cliente = await RegistrarseAsync(factory, "ana@ejemplo.com");
        await CrearTiendaAsync(cliente);
        var pedido = await CrearPedidoAsync(cliente);

        var respuesta = await cliente.PatchAsJsonAsync($"/api/pedidos/{pedido.Id}/estado", new { estado = "Pagado" });

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var actualizado = await respuesta.Content.ReadFromJsonAsync<PedidoDto>();
        Assert.Equal("Pagado", actualizado?.Estado);

        var detalle = await (await cliente.GetAsync($"/api/pedidos/{pedido.Id}")).Content.ReadFromJsonAsync<PedidoDetalleDto>();
        var historial = Assert.Single(detalle!.Historial);
        Assert.Equal("Pendiente", historial.EstadoAnterior);
        Assert.Equal("Pagado", historial.EstadoNuevo);
    }

    [Fact]
    public async Task Cambiar_al_mismo_estado_devuelve_200_sin_historial()
    {
        using var factory = new ApiFactory();
        var cliente = await RegistrarseAsync(factory, "ana@ejemplo.com");
        await CrearTiendaAsync(cliente);
        var pedido = await CrearPedidoAsync(cliente);

        var respuesta = await cliente.PatchAsJsonAsync($"/api/pedidos/{pedido.Id}/estado", new { estado = "Pendiente" });

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var detalle = await (await cliente.GetAsync($"/api/pedidos/{pedido.Id}")).Content.ReadFromJsonAsync<PedidoDetalleDto>();
        Assert.Empty(detalle!.Historial);
    }

    [Theory]
    [InlineData("Cancelado")]
    [InlineData("pagado")]
    [InlineData("1")]
    public async Task Cambiar_a_un_estado_invalido_devuelve_400_sin_cambiar_nada(string estado)
    {
        using var factory = new ApiFactory();
        var cliente = await RegistrarseAsync(factory, "ana@ejemplo.com");
        await CrearTiendaAsync(cliente);
        var pedido = await CrearPedidoAsync(cliente);

        var respuesta = await cliente.PatchAsJsonAsync($"/api/pedidos/{pedido.Id}/estado", new { estado });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Equal("El estado debe ser Pendiente, Pagado o Entregado.", await DetalleAsync(respuesta));
        Assert.Equal("Pendiente", (await ListarAsync(cliente)).Pedidos.Single().Estado);
    }

    [Fact]
    public async Task Cambiar_estado_de_un_pedido_de_otra_tienda_devuelve_404()
    {
        using var factory = new ApiFactory();
        var clienteA = await RegistrarseAsync(factory, "ana@ejemplo.com");
        await CrearTiendaAsync(clienteA);
        var pedidoA = await CrearPedidoAsync(clienteA);

        var clienteB = await RegistrarseAsync(factory, "bruno@ejemplo.com");
        await CrearTiendaAsync(clienteB);

        var respuesta = await clienteB.PatchAsJsonAsync($"/api/pedidos/{pedidoA.Id}/estado", new { estado = "Pagado" });

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
        Assert.Equal("Pendiente", (await ListarAsync(clienteA)).Pedidos.Single().Estado);
    }

    [Fact]
    public async Task Eliminar_devuelve_204_y_oculta_el_pedido_de_listas_y_detalle()
    {
        using var factory = new ApiFactory();
        var cliente = await RegistrarseAsync(factory, "ana@ejemplo.com");
        await CrearTiendaAsync(cliente);
        var pedido = await CrearPedidoAsync(cliente);

        var respuesta = await cliente.DeleteAsync($"/api/pedidos/{pedido.Id}");

        Assert.Equal(HttpStatusCode.NoContent, respuesta.StatusCode);
        Assert.Empty((await ListarAsync(cliente)).Pedidos);
        Assert.Equal(HttpStatusCode.NotFound, (await cliente.GetAsync($"/api/pedidos/{pedido.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await cliente.DeleteAsync($"/api/pedidos/{pedido.Id}")).StatusCode);
    }

    [Fact]
    public async Task Eliminar_un_pedido_de_otra_tienda_devuelve_404_y_no_lo_borra()
    {
        using var factory = new ApiFactory();
        var clienteA = await RegistrarseAsync(factory, "ana@ejemplo.com");
        await CrearTiendaAsync(clienteA);
        var pedidoA = await CrearPedidoAsync(clienteA);

        var clienteB = await RegistrarseAsync(factory, "bruno@ejemplo.com");
        await CrearTiendaAsync(clienteB);

        Assert.Equal(HttpStatusCode.NotFound, (await clienteB.DeleteAsync($"/api/pedidos/{pedidoA.Id}")).StatusCode);
        Assert.Single((await ListarAsync(clienteA)).Pedidos);
    }

    [Fact]
    public async Task Listar_pagina_con_los_valores_por_defecto()
    {
        using var factory = new ApiFactory();
        var cliente = await RegistrarseAsync(factory, "ana@ejemplo.com");
        await CrearTiendaAsync(cliente);
        await CrearPedidoAsync(cliente, Pedido(cliente: "Ana Uno", telefono: "+52 55 1000 0001"));
        await CrearPedidoAsync(cliente, Pedido(cliente: "Ana Dos", telefono: "+52 55 1000 0002"));
        await CrearPedidoAsync(cliente, Pedido(cliente: "Beto Tres", telefono: "+52 55 1000 0003"));

        var lista = await ListarAsync(cliente);

        Assert.Equal(3, lista.Pedidos.Count);
        Assert.Equal(1, lista.Pagina);
        Assert.Equal(20, lista.TamanoPagina);
        Assert.Equal(3, lista.Total);
        Assert.Equal(1, lista.TotalPaginas);
    }

    [Fact]
    public async Task Listar_pagina_y_calcula_el_total_de_paginas()
    {
        using var factory = new ApiFactory();
        var cliente = await RegistrarseAsync(factory, "ana@ejemplo.com");
        await CrearTiendaAsync(cliente);
        for (var i = 1; i <= 5; i++)
        {
            await CrearPedidoAsync(cliente, Pedido(cliente: $"Cliente {i}", telefono: $"+52 55 1000 000{i}"));
        }

        var pagina2 = await ListarAsync(cliente, "?pagina=2&tamanoPagina=2");
        var pagina3 = await ListarAsync(cliente, "?pagina=3&tamanoPagina=2");

        Assert.Equal(2, pagina2.Pagina);
        Assert.Equal(2, pagina2.Pedidos.Count);
        Assert.Equal(5, pagina2.Total);
        Assert.Equal(3, pagina2.TotalPaginas);
        Assert.Single(pagina3.Pedidos);
    }

    [Fact]
    public async Task Listar_combina_estado_rango_de_fechas_y_busqueda()
    {
        using var factory = new ApiFactory();
        var cliente = await RegistrarseAsync(factory, "ana@ejemplo.com");
        await CrearTiendaAsync(cliente);
        var objetivo = await CrearPedidoAsync(cliente, Pedido(
            cliente: "José Núñez", telefono: "+52 55 2222 2222", fechaEntrega: "2026-12-30", estado: "Pagado"));
        await CrearPedidoAsync(cliente, Pedido(
            cliente: "José Ruiz", telefono: "+52 55 3333 3333", fechaEntrega: "2026-12-30", estado: "Pendiente"));
        await CrearPedidoAsync(cliente, Pedido(
            cliente: "José Pérez", telefono: "+52 55 4444 4444", fechaEntrega: "2027-02-01", estado: "Pagado"));

        var lista = await ListarAsync(cliente, "?estado=Pagado&desde=2026-12-29&hasta=2026-12-31&q=nunez");

        var pedido = Assert.Single(lista.Pedidos);
        Assert.Equal(objetivo.Id, pedido.Id);
        Assert.Equal(1, lista.Total);
    }

    [Fact]
    public async Task Listar_busca_sin_distinguir_acentos_ni_mayusculas()
    {
        using var factory = new ApiFactory();
        var cliente = await RegistrarseAsync(factory, "ana@ejemplo.com");
        await CrearTiendaAsync(cliente);
        await CrearPedidoAsync(cliente, Pedido(cliente: "José Núñez"));

        var lista = await ListarAsync(cliente, "?q=NUNEZ");

        Assert.Equal("José Núñez", Assert.Single(lista.Pedidos).Cliente);
    }

    [Theory]
    [InlineData("?estado=Todos")]
    [InlineData("?estado=")]
    public async Task Listar_con_estado_Todos_o_vacio_no_filtra(string query)
    {
        using var factory = new ApiFactory();
        var cliente = await RegistrarseAsync(factory, "ana@ejemplo.com");
        await CrearTiendaAsync(cliente);
        await CrearPedidoAsync(cliente, Pedido(estado: "Pagado"));
        await CrearPedidoAsync(cliente, Pedido(cliente: "Carlos Gómez", telefono: "+52 55 2222 2222"));

        var lista = await ListarAsync(cliente, query);

        Assert.Equal(2, lista.Total);
    }

    [Fact]
    public async Task Listar_no_muestra_pedidos_de_otra_tienda()
    {
        using var factory = new ApiFactory();
        var clienteA = await RegistrarseAsync(factory, "ana@ejemplo.com");
        await CrearTiendaAsync(clienteA);
        await CrearPedidoAsync(clienteA);

        var clienteB = await RegistrarseAsync(factory, "bruno@ejemplo.com");
        await CrearTiendaAsync(clienteB);

        var lista = await ListarAsync(clienteB);

        Assert.Empty(lista.Pedidos);
        Assert.Equal(0, lista.Total);
        Assert.Equal(0, lista.TotalPaginas);
    }

    [Theory]
    [InlineData("?estado=Cancelado", "El estado debe ser Pendiente, Pagado o Entregado.")]
    [InlineData("?desde=30-12-2026", "La fecha 'desde' debe tener el formato AAAA-MM-DD.")]
    [InlineData("?hasta=2026-13-01", "La fecha 'hasta' debe tener el formato AAAA-MM-DD.")]
    [InlineData("?desde=2026-02-30", "La fecha 'desde' debe tener el formato AAAA-MM-DD.")]
    [InlineData("?desde=2026-12-31&hasta=2026-12-30", "La fecha 'desde' no puede ser posterior a la fecha 'hasta'.")]
    [InlineData("?pagina=0", "La página debe ser mayor o igual a 1.")]
    [InlineData("?pagina=abc", "La página debe ser un número entero.")]
    [InlineData("?tamanoPagina=101", "El tamaño de página debe estar entre 1 y 100.")]
    [InlineData("?tamanoPagina=0", "El tamaño de página debe estar entre 1 y 100.")]
    [InlineData("?tamanoPagina=x", "El tamaño de página debe ser un número entero.")]
    public async Task Listar_con_parametros_invalidos_devuelve_400(string query, string motivoEsperado)
    {
        using var factory = new ApiFactory();
        var cliente = await RegistrarseAsync(factory, "ana@ejemplo.com");
        await CrearTiendaAsync(cliente);

        var respuesta = await cliente.GetAsync($"/api/pedidos{query}");

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Equal(motivoEsperado, await DetalleAsync(respuesta));
    }

    [Fact]
    public async Task Listar_sin_tienda_devuelve_404()
    {
        using var factory = new ApiFactory();
        var cliente = await RegistrarseAsync(factory, "ana@ejemplo.com");

        var respuesta = await cliente.GetAsync("/api/pedidos");

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
        Assert.Equal("Todavía no tienes una tienda configurada.", await DetalleAsync(respuesta));
    }

    private static async Task<PedidoDetalleDto> ObtenerDetalleAsync(HttpClient cliente, Guid id) =>
        (await (await cliente.GetAsync($"/api/pedidos/{id}")).Content.ReadFromJsonAsync<PedidoDetalleDto>())!;

    [Fact]
    public async Task Editar_datos_no_altera_el_historial_de_estados()
    {
        using var factory = new ApiFactory();
        var cliente = await RegistrarseAsync(factory, "ana@ejemplo.com");
        await CrearTiendaAsync(cliente);
        var pedido = await CrearPedidoAsync(cliente);
        await cliente.PatchAsJsonAsync($"/api/pedidos/{pedido.Id}/estado", new { estado = "Pagado" });
        var antes = await ObtenerDetalleAsync(cliente, pedido.Id);

        var respuesta = await cliente.PutAsJsonAsync(
            $"/api/pedidos/{pedido.Id}",
            new { cliente = "Carlos Gómez", telefono = "+52 55 1234 5678", monto = 99m, fechaEntrega = "2027-01-05", notas = "" });

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var despues = await ObtenerDetalleAsync(cliente, pedido.Id);
        var cambio = Assert.Single(despues.Historial);
        Assert.Equal(antes.Historial[0].Id, cambio.Id);
        Assert.Equal("Pendiente", cambio.EstadoAnterior);
        Assert.Equal("Pagado", cambio.EstadoNuevo);
        Assert.Equal("Carlos Gómez", despues.Cliente);
    }

    [Fact]
    public async Task El_historial_encadena_los_cambios_de_estado_y_omite_los_repetidos()
    {
        using var factory = new ApiFactory();
        var cliente = await RegistrarseAsync(factory, "ana@ejemplo.com");
        await CrearTiendaAsync(cliente);
        var pedido = await CrearPedidoAsync(cliente);

        await cliente.PatchAsJsonAsync($"/api/pedidos/{pedido.Id}/estado", new { estado = "Pagado" });
        await cliente.PatchAsJsonAsync($"/api/pedidos/{pedido.Id}/estado", new { estado = "Pagado" });
        await cliente.PatchAsJsonAsync($"/api/pedidos/{pedido.Id}/estado", new { estado = "Entregado" });
        await cliente.PatchAsJsonAsync($"/api/pedidos/{pedido.Id}/estado", new { estado = "Pendiente" });

        var detalle = await ObtenerDetalleAsync(cliente, pedido.Id);
        Assert.Equal(
            new[] { ("Pendiente", "Pagado"), ("Pagado", "Entregado"), ("Entregado", "Pendiente") },
            detalle.Historial.Select(h => (h.EstadoAnterior, h.EstadoNuevo)).ToArray());
        Assert.Equal("Pendiente", detalle.Estado);
    }

    [Fact]
    public async Task Cambiar_estado_sin_indicar_el_estado_devuelve_400_sin_historial()
    {
        using var factory = new ApiFactory();
        var cliente = await RegistrarseAsync(factory, "ana@ejemplo.com");
        await CrearTiendaAsync(cliente);
        var pedido = await CrearPedidoAsync(cliente);

        var respuesta = await cliente.PatchAsJsonAsync($"/api/pedidos/{pedido.Id}/estado", new { });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Equal("El estado debe ser Pendiente, Pagado o Entregado.", await DetalleAsync(respuesta));
        Assert.Empty((await ObtenerDetalleAsync(cliente, pedido.Id)).Historial);
    }

    [Fact]
    public async Task Actualizar_sin_cliente_devuelve_400_y_conserva_el_pedido()
    {
        using var factory = new ApiFactory();
        var cliente = await RegistrarseAsync(factory, "ana@ejemplo.com");
        await CrearTiendaAsync(cliente);
        var pedido = await CrearPedidoAsync(cliente);

        var respuesta = await cliente.PutAsJsonAsync(
            $"/api/pedidos/{pedido.Id}",
            new { telefono = "+52 55 1234 5678", monto = 99m, fechaEntrega = "2027-01-05", notas = "" });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Equal("El nombre del cliente debe tener entre 2 y 80 caracteres.", await DetalleAsync(respuesta));
        Assert.Equal("María López", (await ObtenerDetalleAsync(cliente, pedido.Id)).Cliente);
    }

    [Fact]
    public async Task Crear_con_un_monto_que_no_es_numero_devuelve_400_sin_guardar()
    {
        using var factory = new ApiFactory();
        var cliente = await RegistrarseAsync(factory, "ana@ejemplo.com");
        await CrearTiendaAsync(cliente);

        var respuesta = await cliente.PostAsJsonAsync(
            "/api/pedidos",
            new { cliente = "María López", telefono = "+52 55 1234 5678", monto = "abc", fechaEntrega = "2026-12-30", notas = (string?)null });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Empty((await ListarAsync(cliente)).Pedidos);
    }

    [Fact]
    public async Task Listar_busca_por_telefono_escrito_con_separadores()
    {
        using var factory = new ApiFactory();
        var cliente = await RegistrarseAsync(factory, "ana@ejemplo.com");
        await CrearTiendaAsync(cliente);
        await CrearPedidoAsync(cliente, Pedido(cliente: "María López", telefono: "+52 55 3333 3333"));
        await CrearPedidoAsync(cliente, Pedido(cliente: "Carlos Gómez", telefono: "+52 55 2222 2222"));

        var lista = await ListarAsync(cliente, "?q=" + Uri.EscapeDataString("+52 (55) 3333-3333"));

        Assert.Equal("María López", Assert.Single(lista.Pedidos).Cliente);
    }
}
