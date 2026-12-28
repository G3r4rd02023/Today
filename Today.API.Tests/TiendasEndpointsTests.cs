using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Today.Domain.Pedidos;
using Today.Infrastructure.Persistence;

namespace Today.API.Tests;

public class TiendasEndpointsTests
{
    private const string Contrasena = "Secreta123";

    private sealed record SesionDto(string Token, DateTimeOffset ExpiraEn, Guid UsuarioId, string Nombre, string Email);

    private sealed record TiendaDto(Guid Id, string Nombre, string Moneda, string TelefonoWhatsapp, string? Rubro);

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

    private static object Tienda(
        string nombre = "Boutique Luna",
        string moneda = "MXN",
        string telefonoWhatsapp = "+52 55 1234 5678",
        string? rubro = "Ropa") =>
        new { nombre, moneda, telefonoWhatsapp, rubro };

    private static async Task<TiendaDto> CrearTiendaAsync(HttpClient cliente, object? cuerpo = null)
    {
        var respuesta = await cliente.PostAsJsonAsync("/api/tiendas", cuerpo ?? Tienda());
        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        return (await respuesta.Content.ReadFromJsonAsync<TiendaDto>())!;
    }

    private static async Task<TiendaDto?> ObtenerMiaAsync(HttpClient cliente) =>
        await (await cliente.GetAsync("/api/tiendas/mia")).Content.ReadFromJsonAsync<TiendaDto>();

    private static async Task<string?> DetalleAsync(HttpResponseMessage respuesta)
    {
        var problema = await respuesta.Content.ReadFromJsonAsync<JsonNode>();
        return problema?["detail"]?.GetValue<string>();
    }

    private static async Task<int> ContarTiendasAsync(ApiFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var contexto = scope.ServiceProvider.GetRequiredService<TodayDbContext>();
        return await contexto.Tiendas.CountAsync();
    }

    private static async Task SembrarPedidoAsync(ApiFactory factory, Guid tiendaId, bool eliminado = false)
    {
        using var scope = factory.Services.CreateScope();
        var contexto = scope.ServiceProvider.GetRequiredService<TodayDbContext>();
        var pedido = Pedido.Crear(
            tiendaId,
            "María López",
            "+52 55 1234 5678",
            250.50m,
            EstadoPedido.Pendiente,
            new DateOnly(2026, 12, 30),
            null,
            OrigenPedido.Manual,
            new DateTimeOffset(2026, 12, 28, 12, 0, 0, TimeSpan.Zero));
        if (eliminado)
        {
            pedido.Eliminar(new DateTimeOffset(2026, 12, 28, 13, 0, 0, TimeSpan.Zero));
        }
        contexto.Pedidos.Add(pedido);
        await contexto.SaveChangesAsync();
    }

    [Fact]
    public async Task Sin_token_los_endpoints_de_tienda_devuelven_401()
    {
        using var factory = new ApiFactory();
        var cliente = factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.PostAsJsonAsync("/api/tiendas", Tienda())).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.GetAsync("/api/tiendas/mia")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.PutAsJsonAsync("/api/tiendas/mia", Tienda())).StatusCode);
    }

    [Fact]
    public async Task Con_un_token_invalido_devuelve_401()
    {
        using var factory = new ApiFactory();
        var cliente = factory.CreateClient();
        cliente.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", "eyJhbGciOiJIUzI1NiJ9.e30.firma-falsa");

        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.GetAsync("/api/tiendas/mia")).StatusCode);
    }

    [Fact]
    public async Task Obtener_mia_sin_tienda_devuelve_404_con_el_motivo()
    {
        using var factory = new ApiFactory();
        var cliente = await RegistrarseAsync(factory, "ana@ejemplo.com");

        var respuesta = await cliente.GetAsync("/api/tiendas/mia");

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
        Assert.Equal("Todavía no tienes una tienda configurada.", await DetalleAsync(respuesta));
    }

    [Fact]
    public async Task Crear_tienda_devuelve_201_con_los_datos_normalizados_y_los_persiste()
    {
        using var factory = new ApiFactory();
        var cliente = await RegistrarseAsync(factory, "ana@ejemplo.com");

        var respuesta = await cliente.PostAsJsonAsync(
            "/api/tiendas",
            new { nombre = "  Boutique Luna  ", moneda = "MXN", telefonoWhatsapp = "+52 (55) 1234-5678", rubro = "  Ropa  " });

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var creada = await respuesta.Content.ReadFromJsonAsync<TiendaDto>();
        Assert.NotNull(creada);
        Assert.NotEqual(Guid.Empty, creada.Id);
        Assert.Equal("Boutique Luna", creada.Nombre);
        Assert.Equal("MXN", creada.Moneda);
        Assert.Equal("525512345678", creada.TelefonoWhatsapp);
        Assert.Equal("Ropa", creada.Rubro);

        var obtener = await cliente.GetAsync("/api/tiendas/mia");
        Assert.Equal(HttpStatusCode.OK, obtener.StatusCode);
        Assert.Equal(creada, await ObtenerMiaAsync(cliente));
    }

    [Theory]
    [InlineData("L")]
    [InlineData("MXN")]
    [InlineData("USD")]
    public async Task Crear_acepta_las_monedas_permitidas(string moneda)
    {
        using var factory = new ApiFactory();
        var cliente = await RegistrarseAsync(factory, "ana@ejemplo.com");

        var creada = await CrearTiendaAsync(cliente, Tienda(moneda: moneda));

        Assert.Equal(moneda, creada.Moneda);
        Assert.Equal(moneda, (await ObtenerMiaAsync(cliente))?.Moneda);
    }

    [Fact]
    public async Task Crear_una_segunda_tienda_devuelve_409_y_conserva_la_primera()
    {
        using var factory = new ApiFactory();
        var cliente = await RegistrarseAsync(factory, "ana@ejemplo.com");
        var primera = await CrearTiendaAsync(cliente);

        var respuesta = await cliente.PostAsJsonAsync("/api/tiendas", Tienda(nombre: "Otra tienda", moneda: "USD"));

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
        Assert.Equal("Ya tienes una tienda configurada.", await DetalleAsync(respuesta));
        Assert.Equal(primera, await ObtenerMiaAsync(cliente));
        Assert.Equal(1, await ContarTiendasAsync(factory));
    }

    [Theory]
    [InlineData("A", "MXN", "+52 55 1234 5678", null, "entre 2 y 80 caracteres")]
    [InlineData("", "MXN", "+52 55 1234 5678", null, "entre 2 y 80 caracteres")]
    [InlineData("Boutique Luna", "EUR", "+52 55 1234 5678", null, "L, MXN o USD")]
    [InlineData("Boutique Luna", "1", "+52 55 1234 5678", null, "L, MXN o USD")]
    [InlineData("Boutique Luna", "mxn", "+52 55 1234 5678", null, "L, MXN o USD")]
    [InlineData("Boutique Luna", "", "+52 55 1234 5678", null, "L, MXN o USD")]
    [InlineData("Boutique Luna", "MXN", "abc12345", null, "entre 8 y 15 dígitos")]
    [InlineData("Boutique Luna", "MXN", "1234567", null, "entre 8 y 15 dígitos")]
    public async Task Crear_con_datos_invalidos_devuelve_400_sin_guardar(
        string nombre, string moneda, string telefono, string? rubro, string motivoEsperado)
    {
        using var factory = new ApiFactory();
        var cliente = await RegistrarseAsync(factory, "ana@ejemplo.com");

        var respuesta = await cliente.PostAsJsonAsync("/api/tiendas", Tienda(nombre, moneda, telefono, rubro));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        var problema = await respuesta.Content.ReadFromJsonAsync<JsonNode>();
        Assert.Equal(400, problema?["status"]?.GetValue<int>());
        Assert.Contains(motivoEsperado, problema?["detail"]?.GetValue<string>());
        Assert.Equal(0, await ContarTiendasAsync(factory));
    }

    [Fact]
    public async Task Crear_con_un_rubro_demasiado_largo_devuelve_400_sin_guardar()
    {
        using var factory = new ApiFactory();
        var cliente = await RegistrarseAsync(factory, "ana@ejemplo.com");

        var respuesta = await cliente.PostAsJsonAsync("/api/tiendas", Tienda(rubro: new string('r', 81)));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Contains("no puede superar 80 caracteres", await DetalleAsync(respuesta));
        Assert.Equal(0, await ContarTiendasAsync(factory));
    }

    [Fact]
    public async Task Actualizar_tienda_devuelve_200_y_persiste_los_cambios()
    {
        using var factory = new ApiFactory();
        var cliente = await RegistrarseAsync(factory, "ana@ejemplo.com");
        var creada = await CrearTiendaAsync(cliente);

        var respuesta = await cliente.PutAsJsonAsync(
            "/api/tiendas/mia",
            new { nombre = "  Luna Nueva  ", moneda = "USD", telefonoWhatsapp = "+1 (555) 123-4567", rubro = "" });

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var actualizada = await respuesta.Content.ReadFromJsonAsync<TiendaDto>();
        Assert.NotNull(actualizada);
        Assert.Equal(creada.Id, actualizada.Id);
        Assert.Equal("Luna Nueva", actualizada.Nombre);
        Assert.Equal("USD", actualizada.Moneda);
        Assert.Equal("15551234567", actualizada.TelefonoWhatsapp);
        Assert.Null(actualizada.Rubro);
        Assert.Equal(actualizada, await ObtenerMiaAsync(cliente));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task No_permite_cambiar_la_moneda_cuando_la_tienda_ya_tiene_pedidos(bool pedidoEliminado)
    {
        using var factory = new ApiFactory();
        var cliente = await RegistrarseAsync(factory, "ana@ejemplo.com");
        var creada = await CrearTiendaAsync(cliente);
        await SembrarPedidoAsync(factory, creada.Id, eliminado: pedidoEliminado);

        var respuesta = await cliente.PutAsJsonAsync(
            "/api/tiendas/mia",
            new { nombre = "Luna Nueva", moneda = "USD", telefonoWhatsapp = "+52 55 1234 5678", rubro = "Ropa" });

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
        Assert.Equal(
            "No puedes cambiar la moneda porque la tienda ya tiene pedidos.",
            await DetalleAsync(respuesta));
        Assert.Equal(creada, await ObtenerMiaAsync(cliente));
    }

    [Fact]
    public async Task Con_pedidos_permite_editar_otros_datos_si_la_moneda_no_cambia()
    {
        using var factory = new ApiFactory();
        var cliente = await RegistrarseAsync(factory, "ana@ejemplo.com");
        var creada = await CrearTiendaAsync(cliente);
        await SembrarPedidoAsync(factory, creada.Id);

        var respuesta = await cliente.PutAsJsonAsync(
            "/api/tiendas/mia",
            new { nombre = "Luna Nueva", moneda = "MXN", telefonoWhatsapp = "+52 55 1234 5678", rubro = "Ropa" });

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var actualizada = await respuesta.Content.ReadFromJsonAsync<TiendaDto>();
        Assert.NotNull(actualizada);
        Assert.Equal(creada.Id, actualizada.Id);
        Assert.Equal("Luna Nueva", actualizada.Nombre);
        Assert.Equal("MXN", actualizada.Moneda);
        Assert.Equal(actualizada, await ObtenerMiaAsync(cliente));
    }

    [Fact]
    public async Task Actualizar_sin_tienda_devuelve_404()
    {
        using var factory = new ApiFactory();
        var cliente = await RegistrarseAsync(factory, "ana@ejemplo.com");

        var respuesta = await cliente.PutAsJsonAsync("/api/tiendas/mia", Tienda());

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
        Assert.Equal("Todavía no tienes una tienda configurada.", await DetalleAsync(respuesta));
    }

    [Theory]
    [InlineData("A", "MXN", "+1 555 123 4567", null, "entre 2 y 80 caracteres")]
    [InlineData("Luna Nueva", "EUR", "+1 555 123 4567", null, "L, MXN o USD")]
    [InlineData("Luna Nueva", "1", "+1 555 123 4567", null, "L, MXN o USD")]
    [InlineData("Luna Nueva", "USD", "abc12345", null, "entre 8 y 15 dígitos")]
    public async Task Actualizar_con_datos_invalidos_devuelve_400_y_conserva_la_tienda(
        string nombre, string moneda, string telefono, string? rubro, string motivoEsperado)
    {
        using var factory = new ApiFactory();
        var cliente = await RegistrarseAsync(factory, "ana@ejemplo.com");
        var creada = await CrearTiendaAsync(cliente);

        var respuesta = await cliente.PutAsJsonAsync("/api/tiendas/mia", Tienda(nombre, moneda, telefono, rubro));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Contains(motivoEsperado, await DetalleAsync(respuesta));
        Assert.Equal(creada, await ObtenerMiaAsync(cliente));
    }

    [Fact]
    public async Task Actualizar_con_un_rubro_demasiado_largo_devuelve_400_y_conserva_la_tienda()
    {
        using var factory = new ApiFactory();
        var cliente = await RegistrarseAsync(factory, "ana@ejemplo.com");
        var creada = await CrearTiendaAsync(cliente);

        var respuesta = await cliente.PutAsJsonAsync("/api/tiendas/mia", Tienda(rubro: new string('r', 81)));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Contains("no puede superar 80 caracteres", await DetalleAsync(respuesta));
        Assert.Equal(creada, await ObtenerMiaAsync(cliente));
    }

    [Fact]
    public async Task Cada_usuario_solo_ve_y_edita_su_propia_tienda()
    {
        using var factory = new ApiFactory();
        var clienteA = await RegistrarseAsync(factory, "ana@ejemplo.com");
        var clienteB = await RegistrarseAsync(factory, "bruno@ejemplo.com");

        var tiendaA = await CrearTiendaAsync(clienteA, Tienda(nombre: "Tienda A"));

        Assert.Equal(HttpStatusCode.NotFound, (await clienteB.GetAsync("/api/tiendas/mia")).StatusCode);
        var intentoEditarB = await clienteB.PutAsJsonAsync("/api/tiendas/mia", Tienda(nombre: "Intento B"));
        Assert.Equal(HttpStatusCode.NotFound, intentoEditarB.StatusCode);
        Assert.Equal("Todavía no tienes una tienda configurada.", await DetalleAsync(intentoEditarB));
        Assert.Equal(tiendaA, await ObtenerMiaAsync(clienteA));

        var tiendaB = await CrearTiendaAsync(clienteB, Tienda(nombre: "Tienda B", moneda: "USD"));
        Assert.NotEqual(tiendaA.Id, tiendaB.Id);

        Assert.Equal(tiendaA, await ObtenerMiaAsync(clienteA));
        Assert.Equal(tiendaB, await ObtenerMiaAsync(clienteB));
        Assert.Equal(2, await ContarTiendasAsync(factory));
    }

    [Fact]
    public async Task La_api_ignora_un_usuarioId_enviado_en_el_cuerpo()
    {
        using var factory = new ApiFactory();
        var sesionA = await RegistrarAsync(factory.CreateClient(), "ana@ejemplo.com");
        var clienteA = factory.CreateClient();
        clienteA.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sesionA.Token);
        var clienteB = await RegistrarseAsync(factory, "bruno@ejemplo.com");

        var respuestaCrear = await clienteB.PostAsJsonAsync(
            "/api/tiendas",
            new { nombre = "Tienda B", moneda = "MXN", telefonoWhatsapp = "+52 55 1234 5678", rubro = (string?)null, usuarioId = sesionA.UsuarioId });
        Assert.Equal(HttpStatusCode.Created, respuestaCrear.StatusCode);
        var tiendaB = await respuestaCrear.Content.ReadFromJsonAsync<TiendaDto>();

        // La tienda la creó B, no A: A sigue sin tienda.
        Assert.Equal(HttpStatusCode.NotFound, (await clienteA.GetAsync("/api/tiendas/mia")).StatusCode);

        var tiendaA = await CrearTiendaAsync(clienteA, Tienda(nombre: "Tienda A"));

        // B manda el usuarioId de A al editar: la API edita la tienda de B y deja intacta la de A.
        var respuestaEditar = await clienteB.PutAsJsonAsync(
            "/api/tiendas/mia",
            new { nombre = "Tienda B editada", moneda = "MXN", telefonoWhatsapp = "+52 55 1234 5678", rubro = (string?)null, usuarioId = sesionA.UsuarioId });
        Assert.Equal(HttpStatusCode.OK, respuestaEditar.StatusCode);
        var tiendaBEditada = await respuestaEditar.Content.ReadFromJsonAsync<TiendaDto>();
        Assert.NotNull(tiendaBEditada);
        Assert.Equal(tiendaB?.Id, tiendaBEditada.Id);
        Assert.Equal("Tienda B editada", tiendaBEditada.Nombre);

        Assert.Equal(tiendaA, await ObtenerMiaAsync(clienteA));
        Assert.Equal(2, await ContarTiendasAsync(factory));
    }
}
