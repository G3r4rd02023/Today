using Today.Application.Auth.IniciarSesion;
using Today.Application.Excepciones;
using Today.Application.Tests.Fakes;
using Today.Domain.Usuarios;

namespace Today.Application.Tests.Auth;

public class IniciarSesionCasoDeUsoTests
{
    private readonly FakeUsuarioRepository _usuarios = new();
    private readonly FakeHasher _hasher = new();
    private readonly FakeReloj _reloj = new();
    private readonly IniciarSesionCasoDeUso _casoDeUso;

    public IniciarSesionCasoDeUsoTests()
    {
        _casoDeUso = new IniciarSesionCasoDeUso(_usuarios, _hasher, new FakeGeneradorTokenAcceso(_reloj));

        _usuarios.Usuarios.Add(Usuario.Crear("Ana Pérez", "ana@ejemplo.com", _hasher.Hashear("Secreta123"), _reloj.Ahora));
    }

    [Fact]
    public async Task Devuelve_una_sesion_con_credenciales_correctas()
    {
        var sesion = await _casoDeUso.EjecutarAsync(new IniciarSesionSolicitud("ana@ejemplo.com", "Secreta123"), default);

        Assert.Equal("ana@ejemplo.com", sesion.Email);
        Assert.Equal("Ana Pérez", sesion.Nombre);
        Assert.StartsWith("jwt-de-prueba-", sesion.Token);
    }

    [Fact]
    public async Task Acepta_el_correo_con_mayusculas_y_espacios()
    {
        var sesion = await _casoDeUso.EjecutarAsync(new IniciarSesionSolicitud("  ANA@Ejemplo.com ", "Secreta123"), default);

        Assert.Equal("ana@ejemplo.com", sesion.Email);
    }

    [Fact]
    public async Task Rechaza_una_contrasena_incorrecta()
    {
        await Assert.ThrowsAsync<CredencialesInvalidasException>(() =>
            _casoDeUso.EjecutarAsync(new IniciarSesionSolicitud("ana@ejemplo.com", "otra-clave"), default));
    }

    [Fact]
    public async Task Rechaza_un_correo_que_no_existe_con_el_mismo_error()
    {
        await Assert.ThrowsAsync<CredencialesInvalidasException>(() =>
            _casoDeUso.EjecutarAsync(new IniciarSesionSolicitud("nadie@ejemplo.com", "Secreta123"), default));
    }

    [Fact]
    public async Task Rechaza_un_correo_invalido_con_el_mismo_error()
    {
        await Assert.ThrowsAsync<CredencialesInvalidasException>(() =>
            _casoDeUso.EjecutarAsync(new IniciarSesionSolicitud("no-es-correo", "Secreta123"), default));
    }

    [Fact]
    public async Task Rechaza_una_contrasena_vacia()
    {
        await Assert.ThrowsAsync<CredencialesInvalidasException>(() =>
            _casoDeUso.EjecutarAsync(new IniciarSesionSolicitud("ana@ejemplo.com", string.Empty), default));
    }
}
