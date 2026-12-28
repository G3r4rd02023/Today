using Today.Application.Auth.RegistrarUsuario;
using Today.Application.Excepciones;
using Today.Application.Tests.Fakes;
using Today.Domain.Excepciones;
using Today.Domain.Usuarios;

namespace Today.Application.Tests.Auth;

public class RegistrarUsuarioCasoDeUsoTests
{
    private readonly FakeUsuarioRepository _usuarios = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeReloj _reloj = new();
    private readonly RegistrarUsuarioCasoDeUso _casoDeUso;

    public RegistrarUsuarioCasoDeUsoTests()
    {
        _casoDeUso = new RegistrarUsuarioCasoDeUso(
            _usuarios,
            new FakeHasher(),
            new FakeGeneradorTokenAcceso(_reloj),
            _reloj,
            _unitOfWork);
    }

    [Fact]
    public async Task Registra_al_usuario_y_devuelve_una_sesion()
    {
        var sesion = await _casoDeUso.EjecutarAsync(
            new RegistrarUsuarioSolicitud("Ana Pérez", "Ana@Ejemplo.com", "Secreta123"), default);

        Assert.Equal("Ana Pérez", sesion.Nombre);
        Assert.Equal("ana@ejemplo.com", sesion.Email);
        Assert.StartsWith("jwt-de-prueba-", sesion.Token);
        Assert.Equal(1, _unitOfWork.GuardadoCount);
    }

    [Fact]
    public async Task Guarda_la_contrasena_hasheada_y_nunca_en_texto_plano()
    {
        await _casoDeUso.EjecutarAsync(
            new RegistrarUsuarioSolicitud("Ana Pérez", "ana@ejemplo.com", "Secreta123"), default);

        var usuario = Assert.Single(_usuarios.Usuarios);
        Assert.Equal(new FakeHasher().Hashear("Secreta123"), usuario.PasswordHash);
        Assert.DoesNotContain("Secreta123", usuario.PasswordHash);
    }

    [Fact]
    public async Task Rechaza_un_correo_ya_registrado()
    {
        await _casoDeUso.EjecutarAsync(
            new RegistrarUsuarioSolicitud("Ana Pérez", "ana@ejemplo.com", "Secreta123"), default);

        await Assert.ThrowsAsync<ConflictoException>(() => _casoDeUso.EjecutarAsync(
            new RegistrarUsuarioSolicitud("Otra Ana", "ANA@ejemplo.com", "OtraClave456"), default));

        Assert.Single(_usuarios.Usuarios);
        Assert.Equal(1, _unitOfWork.GuardadoCount);
    }

    [Fact]
    public async Task Rechaza_una_contrasena_demasiado_corta_sin_guardar_nada()
    {
        await Assert.ThrowsAsync<DominioException>(() => _casoDeUso.EjecutarAsync(
            new RegistrarUsuarioSolicitud("Ana Pérez", "ana@ejemplo.com", "corta"), default));

        Assert.Empty(_usuarios.Usuarios);
        Assert.Equal(0, _unitOfWork.GuardadoCount);
    }

    [Fact]
    public async Task Rechaza_un_correo_invalido_sin_guardar_nada()
    {
        await Assert.ThrowsAsync<DominioException>(() => _casoDeUso.EjecutarAsync(
            new RegistrarUsuarioSolicitud("Ana Pérez", "no-es-un-correo", "Secreta123"), default));

        Assert.Empty(_usuarios.Usuarios);
    }

    [Fact]
    public async Task Rechaza_un_nombre_demasiado_corto()
    {
        await Assert.ThrowsAsync<DominioException>(() => _casoDeUso.EjecutarAsync(
            new RegistrarUsuarioSolicitud("A", "ana@ejemplo.com", "Secreta123"), default));

        Assert.Empty(_usuarios.Usuarios);
    }
}
