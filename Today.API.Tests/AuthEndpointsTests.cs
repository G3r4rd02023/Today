using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace Today.API.Tests;

public class AuthEndpointsTests
{
    private const string Contrasena = "Secreta123";

    private sealed record SesionDto(string Token, DateTimeOffset ExpiraEn, Guid UsuarioId, string Nombre, string Email);

    private static Task<HttpResponseMessage> RegistrarAsync(HttpClient cliente, string email, string contrasena = Contrasena) =>
        cliente.PostAsJsonAsync("/api/auth/registro", new { nombre = "Ana Pérez", email, contrasena });

    private static Task<HttpResponseMessage> LoginAsync(HttpClient cliente, string email, string contrasena) =>
        cliente.PostAsJsonAsync("/api/auth/login", new { email, contrasena });

    [Fact]
    public async Task Registro_devuelve_201_con_la_sesion_iniciada()
    {
        using var factory = new ApiFactory();
        var cliente = factory.CreateClient();

        var respuesta = await RegistrarAsync(cliente, "ana@ejemplo.com");

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var sesion = await respuesta.Content.ReadFromJsonAsync<SesionDto>();
        Assert.NotNull(sesion);
        Assert.Equal("ana@ejemplo.com", sesion.Email);
        Assert.False(string.IsNullOrEmpty(sesion.Token));
    }

    [Fact]
    public async Task Registro_con_un_correo_ya_usado_devuelve_409()
    {
        using var factory = new ApiFactory();
        var cliente = factory.CreateClient();
        await RegistrarAsync(cliente, "ana@ejemplo.com");

        var respuesta = await RegistrarAsync(cliente, "ANA@ejemplo.com");

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
        var problema = await respuesta.Content.ReadFromJsonAsync<JsonNode>();
        Assert.Equal(409, problema?["status"]?.GetValue<int>());
    }

    [Fact]
    public async Task Registro_con_contrasena_corta_devuelve_400_con_el_motivo()
    {
        using var factory = new ApiFactory();
        var cliente = factory.CreateClient();

        var respuesta = await RegistrarAsync(cliente, "ana@ejemplo.com", "corta");

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        var problema = await respuesta.Content.ReadFromJsonAsync<JsonNode>();
        Assert.Contains("al menos 8 caracteres", problema?["detail"]?.GetValue<string>());
    }

    [Fact]
    public async Task Login_con_credenciales_correctas_devuelve_200_y_un_token()
    {
        using var factory = new ApiFactory();
        var cliente = factory.CreateClient();
        await RegistrarAsync(cliente, "ana@ejemplo.com");

        var respuesta = await LoginAsync(cliente, "ana@ejemplo.com", Contrasena);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var sesion = await respuesta.Content.ReadFromJsonAsync<SesionDto>();
        Assert.False(string.IsNullOrEmpty(sesion?.Token));
    }

    [Fact]
    public async Task Login_con_contrasena_incorrecta_devuelve_401()
    {
        using var factory = new ApiFactory();
        var cliente = factory.CreateClient();
        await RegistrarAsync(cliente, "ana@ejemplo.com");

        var respuesta = await LoginAsync(cliente, "ana@ejemplo.com", "otra-clave");

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Fact]
    public async Task Login_con_un_correo_inexistente_devuelve_el_mismo_401()
    {
        using var factory = new ApiFactory();
        var cliente = factory.CreateClient();

        var respuesta = await LoginAsync(cliente, "nadie@ejemplo.com", Contrasena);

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Fact]
    public async Task Recuperar_devuelve_202_aunque_el_correo_no_exista_y_no_envia_nada()
    {
        using var factory = new ApiFactory();
        var cliente = factory.CreateClient();

        var respuesta = await cliente.PostAsJsonAsync("/api/auth/recuperar", new { email = "nadie@ejemplo.com" });

        Assert.Equal(HttpStatusCode.Accepted, respuesta.StatusCode);
        Assert.Empty(factory.Correos.Tokens);
    }

    [Fact]
    public async Task Recuperar_con_un_correo_existente_envia_un_token()
    {
        using var factory = new ApiFactory();
        var cliente = factory.CreateClient();
        await RegistrarAsync(cliente, "ana@ejemplo.com");

        var respuesta = await cliente.PostAsJsonAsync("/api/auth/recuperar", new { email = "ana@ejemplo.com" });

        Assert.Equal(HttpStatusCode.Accepted, respuesta.StatusCode);
        Assert.Single(factory.Correos.Tokens);
    }

    [Fact]
    public async Task Restablecer_con_un_token_inventado_devuelve_400()
    {
        using var factory = new ApiFactory();
        var cliente = factory.CreateClient();

        var respuesta = await cliente.PostAsJsonAsync(
            "/api/auth/restablecer",
            new { token = "token-inventado", nuevaContrasena = "NuevaClave456" });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    [Fact]
    public async Task Flujo_completo_de_recuperacion_cambia_la_contrasena_y_el_token_no_se_reutiliza()
    {
        using var factory = new ApiFactory();
        var cliente = factory.CreateClient();
        await RegistrarAsync(cliente, "ana@ejemplo.com");

        await cliente.PostAsJsonAsync("/api/auth/recuperar", new { email = "ana@ejemplo.com" });
        var token = Assert.Single(factory.Correos.Tokens);

        var restablecer = await cliente.PostAsJsonAsync(
            "/api/auth/restablecer",
            new { token, nuevaContrasena = "NuevaClave456" });
        Assert.Equal(HttpStatusCode.NoContent, restablecer.StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(cliente, "ana@ejemplo.com", Contrasena)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(cliente, "ana@ejemplo.com", "NuevaClave456")).StatusCode);

        var reutilizar = await cliente.PostAsJsonAsync(
            "/api/auth/restablecer",
            new { token, nuevaContrasena = "OtraClave789" });
        Assert.Equal(HttpStatusCode.BadRequest, reutilizar.StatusCode);
    }

    [Fact]
    public async Task Yo_sin_token_devuelve_401()
    {
        using var factory = new ApiFactory();
        var cliente = factory.CreateClient();

        var respuesta = await cliente.GetAsync("/api/auth/yo");

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Fact]
    public async Task Yo_con_el_token_de_la_sesion_devuelve_el_usuario()
    {
        using var factory = new ApiFactory();
        var cliente = factory.CreateClient();
        var sesion = await (await RegistrarAsync(cliente, "ana@ejemplo.com")).Content.ReadFromJsonAsync<SesionDto>();

        var peticion = new HttpRequestMessage(HttpMethod.Get, "/api/auth/yo");
        peticion.Headers.Authorization = new AuthenticationHeaderValue("Bearer", sesion!.Token);
        var respuesta = await cliente.SendAsync(peticion);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonNode>();
        Assert.Equal("ana@ejemplo.com", cuerpo?["email"]?.GetValue<string>());
        Assert.Equal(sesion.UsuarioId.ToString(), cuerpo?["usuarioId"]?.GetValue<string>());
    }

    [Fact]
    public async Task Yo_con_un_token_manipulado_devuelve_401()
    {
        using var factory = new ApiFactory();
        var cliente = factory.CreateClient();

        var peticion = new HttpRequestMessage(HttpMethod.Get, "/api/auth/yo");
        peticion.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "eyJhbGciOiJIUzI1NiJ9.e30.firma-falsa");
        var respuesta = await cliente.SendAsync(peticion);

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }
}
