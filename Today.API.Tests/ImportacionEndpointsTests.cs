using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace Today.API.Tests;

public class ImportacionEndpointsTests
{
    private const string Contrasena = "Secreta123";

    private sealed record SesionDto(string Token);

    private sealed record ValidacionDto(
        List<FilaValidaDto> Validas,
        List<ErrorFilaDto> Errores);

    private sealed record FilaValidaDto(int NumeroFila, string Cliente, string Telefono, decimal Monto);

    private sealed record ErrorFilaDto(int NumeroFila, string Columna, string Motivo);

    private sealed record ConfirmacionDto(int Cantidad);

    [Fact]
    public async Task Importacion_sin_autenticacion_devuelve_401_en_los_tres_endpoints()
    {
        using var factory = new ApiFactory();
        var cliente = factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.GetAsync("/api/importacion/plantilla")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.PostAsync("/api/importacion/validar", new MultipartFormDataContent())).StatusCode);
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await cliente.PostAsJsonAsync("/api/importacion/confirmar", new { filas = Array.Empty<object>() })).StatusCode);
    }

    [Fact]
    public async Task Plantilla_devuelve_las_columnas_exactas()
    {
        using var factory = new ApiFactory();
        var cliente = await PrepararClienteConTiendaAsync(factory, "importacion-plantilla@ejemplo.com");

        var respuesta = await cliente.GetAsync("/api/importacion/plantilla");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal("plantilla_pedidos.csv", respuesta.Content.Headers.ContentDisposition!.FileName!.Trim('"'));
        var contenido = await respuesta.Content.ReadAsByteArrayAsync();
        Assert.Contains(
            "estado,cliente,monto,teléfono,fecha_entrega",
            Encoding.UTF8.GetString(contenido));
    }

    [Fact]
    public async Task Validar_recibe_multipart_y_devuelve_validas_y_errores_sin_guardar()
    {
        using var factory = new ApiFactory();
        var cliente = await PrepararClienteConTiendaAsync(factory, "importacion-validar@ejemplo.com");
        using var formulario = new MultipartFormDataContent();
        using var contenido = new StringContent(
            "estado,cliente,monto,teléfono,fecha_entrega\r\n" +
            "Pendiente,Ana,100,+52 55 1234 5678,2026-12-30\r\n" +
            "Pendiente,Bruno,100,123,2026-02-30\r\n",
            Encoding.UTF8,
            "text/csv");
        formulario.Add(contenido, "archivo", "pedidos.csv");

        var respuesta = await cliente.PostAsync("/api/importacion/validar", formulario);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var resultado = (await respuesta.Content.ReadFromJsonAsync<ValidacionDto>())!;
        Assert.Single(resultado.Validas);
        Assert.Equal(2, resultado.Errores.Count);
        Assert.Equal("teléfono", resultado.Errores[0].Columna);

        var pedidos = await cliente.GetFromJsonAsync<JsonElement>("/api/pedidos?pagina=1");
        Assert.Equal(0, pedidos.GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task Confirmar_crea_las_filas_validas_y_devuelve_404_sin_tienda()
    {
        using var factory = new ApiFactory();
        var cliente = await RegistrarseAsync(factory, "importacion-confirmar@ejemplo.com");

        var sinTienda = await cliente.PostAsJsonAsync(
            "/api/importacion/confirmar",
            new
            {
                filas = new[]
                {
                    new
                    {
                        numeroFila = 2,
                        cliente = "Ana",
                        telefono = "525512345678",
                        monto = 100m,
                        estado = "Pendiente",
                        fechaEntrega = "2026-12-30",
                    },
                },
            });
        Assert.Equal(HttpStatusCode.NotFound, sinTienda.StatusCode);

        await CrearTiendaAsync(cliente);
        var respuesta = await cliente.PostAsJsonAsync(
            "/api/importacion/confirmar",
            new
            {
                filas = new[]
                {
                    new
                    {
                        numeroFila = 2,
                        cliente = "Ana",
                        telefono = "525512345678",
                        monto = 100m,
                        estado = "Pendiente",
                        fechaEntrega = "2026-12-30",
                    },
                },
            });

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var confirmacion = (await respuesta.Content.ReadFromJsonAsync<ConfirmacionDto>())!;
        Assert.Equal(1, confirmacion.Cantidad);
    }

    private static async Task<HttpClient> PrepararClienteConTiendaAsync(ApiFactory factory, string email)
    {
        var cliente = await RegistrarseAsync(factory, email);
        await CrearTiendaAsync(cliente);
        return cliente;
    }

    private static async Task CrearTiendaAsync(HttpClient cliente)
    {
        var respuesta = await cliente.PostAsJsonAsync(
            "/api/tiendas",
            new
            {
                nombre = "Boutique Luna",
                moneda = "MXN",
                telefonoWhatsapp = "+52 55 1234 5678",
                rubro = "Ropa",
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
