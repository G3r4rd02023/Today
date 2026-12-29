using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace Today.API.Tests;

public class CobrosEndpointsTests
{
    private const string Contrasena = "Secreta123";

    private sealed record SesionDto(string Token);

    private sealed record ResumenDto(decimal Total, int Cantidad);

    private sealed record PedidoDto(string Cliente, decimal Monto, string Estado);

    private sealed record PendientesDto(List<PedidoDto> Pedidos);

    [Fact]
    public async Task Cobros_sin_autenticacion_devuelve_401()
    {
        using var factory = new ApiFactory();
        var cliente = factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.GetAsync("/api/cobros/resumen")).StatusCode);
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await cliente.GetAsync("/api/cobros/pendientes?orden=antiguedad")).StatusCode);
    }

    [Fact]
    public async Task Cobros_sin_tienda_devuelve_404()
    {
        using var factory = new ApiFactory();
        var cliente = await RegistrarseAsync(factory, "cobros-sin-tienda@ejemplo.com");

        Assert.Equal(HttpStatusCode.NotFound, (await cliente.GetAsync("/api/cobros/resumen")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await cliente.GetAsync("/api/cobros/pendientes")).StatusCode);
    }

    [Fact]
    public async Task Resumen_devuelve_total_y_cantidad_solo_de_pedidos_pendientes()
    {
        using var factory = new ApiFactory();
        var cliente = await PrepararClienteConTiendaAsync(factory, "cobros-resumen@ejemplo.com");

        await CrearPedidoAsync(cliente, "Ana", 100m, "2026-12-29");
        await CrearPedidoAsync(cliente, "Bruno", 250.50m, "2026-12-30");
        await CrearPedidoAsync(cliente, "Pagado", 900m, "2026-12-30", "Pagado");

        var respuesta = await cliente.GetAsync("/api/cobros/resumen");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var resumen = (await respuesta.Content.ReadFromJsonAsync<ResumenDto>())!;
        Assert.Equal(350.50m, resumen.Total);
        Assert.Equal(2, resumen.Cantidad);
    }

    [Fact]
    public async Task Pendientes_acepta_los_dos_ordenes_y_rechaza_uno_invalido()
    {
        using var factory = new ApiFactory();
        var cliente = await PrepararClienteConTiendaAsync(factory, "cobros-orden@ejemplo.com");

        await CrearPedidoAsync(cliente, "Entrega posterior", 100m, "2026-12-31");
        await CrearPedidoAsync(cliente, "Entrega anterior", 200m, "2026-12-29");

        var porEntrega = await cliente.GetFromJsonAsync<PendientesDto>("/api/cobros/pendientes?orden=entrega");
        var porAntiguedad = await cliente.GetFromJsonAsync<PendientesDto>("/api/cobros/pendientes");
        var invalido = await cliente.GetAsync("/api/cobros/pendientes?orden=importe");

        Assert.Equal(["Entrega anterior", "Entrega posterior"], porEntrega!.Pedidos.Select(p => p.Cliente).ToArray());
        Assert.Equal(["Entrega posterior", "Entrega anterior"], porAntiguedad!.Pedidos.Select(p => p.Cliente).ToArray());
        Assert.Equal(HttpStatusCode.BadRequest, invalido.StatusCode);
    }

    private static async Task<HttpClient> PrepararClienteConTiendaAsync(ApiFactory factory, string email)
    {
        var cliente = await RegistrarseAsync(factory, email);
        var tienda = await cliente.PostAsJsonAsync(
            "/api/tiendas",
            new
            {
                nombre = "Boutique Luna",
                moneda = "MXN",
                telefonoWhatsapp = "+52 55 1234 5678",
                rubro = "Ropa",
            });
        Assert.Equal(HttpStatusCode.Created, tienda.StatusCode);
        return cliente;
    }

    private static async Task CrearPedidoAsync(
        HttpClient cliente,
        string nombre,
        decimal monto,
        string fechaEntrega,
        string? estado = null)
    {
        var respuesta = await cliente.PostAsJsonAsync(
            "/api/pedidos",
            new
            {
                cliente = nombre,
                telefono = "+52 55 1234 5678",
                monto,
                fechaEntrega,
                notas = (string?)null,
                estado,
            });
        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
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
