using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace Today.API.Tests;

public class PanelEndpointsTests
{
    private const string Contrasena = "Secreta123";

    private sealed record SesionDto(string Token);

    private sealed record EntregasHoyDto(int Total, List<PedidoDto> Pedidos);

    private sealed record PedidoDto(string Cliente, string Estado);

    private sealed record ResumenHoyDto(EntregasHoyDto EntregasHoy);

    [Fact]
    public async Task Hoy_sin_autenticacion_devuelve_401()
    {
        using var factory = new ApiFactory();

        var respuesta = await factory.CreateClient().GetAsync("/api/panel/hoy");

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Fact]
    public async Task Hoy_sin_tienda_devuelve_404()
    {
        using var factory = new ApiFactory();
        var cliente = await RegistrarseAsync(factory, "panel-sin-tienda@ejemplo.com");

        var respuesta = await cliente.GetAsync("/api/panel/hoy");

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
    }

    [Fact]
    public async Task Hoy_con_tienda_sin_pedidos_devuelve_cero()
    {
        using var factory = new ApiFactory();
        var cliente = await RegistrarseAsync(factory, "panel-vacio@ejemplo.com");

        var crearTienda = await cliente.PostAsJsonAsync(
            "/api/tiendas",
            new
            {
                nombre = "Boutique Luna",
                moneda = "MXN",
                telefonoWhatsapp = "+52 55 1234 5678",
                rubro = "Ropa",
            });
        Assert.Equal(HttpStatusCode.Created, crearTienda.StatusCode);

        var respuesta = await cliente.GetAsync("/api/panel/hoy");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var resumen = (await respuesta.Content.ReadFromJsonAsync<ResumenHoyDto>())!;
        Assert.Equal(0, resumen.EntregasHoy.Total);
        Assert.Empty(resumen.EntregasHoy.Pedidos);
    }

    private static async Task<HttpClient> RegistrarseAsync(ApiFactory factory, string email)
    {
        var cliente = factory.CreateClient();
        var registro = await cliente.PostAsJsonAsync(
            "/api/auth/registro",
            new { nombre = "Ana Pérez", email, contrasena = Contrasena });
        Assert.Equal(HttpStatusCode.Created, registro.StatusCode);

        var sesion = (await registro.Content.ReadFromJsonAsync<SesionDto>())!;
        cliente.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", sesion.Token);
        return cliente;
    }
}
