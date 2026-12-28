using Today.Application.Auth.RestablecerContrasena;
using Today.Application.Excepciones;
using Today.Application.Tests.Fakes;
using Today.Domain.Excepciones;
using Today.Domain.Usuarios;

namespace Today.Application.Tests.Auth;

public class RestablecerContrasenaCasoDeUsoTests
{
    private const string TokenValido = FakeGeneradorTokenRecuperacion.TokenPlano;

    private readonly FakeUsuarioRepository _usuarios = new();
    private readonly FakeTokenRecuperacionRepository _tokens = new();
    private readonly FakeHasher _hasher = new();
    private readonly FakeGeneradorTokenRecuperacion _generador = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeReloj _reloj = new();
    private readonly RestablecerContrasenaCasoDeUso _casoDeUso;
    private readonly Usuario _usuario;

    public RestablecerContrasenaCasoDeUsoTests()
    {
        _casoDeUso = new RestablecerContrasenaCasoDeUso(
            _usuarios, _tokens, _hasher, _generador, _reloj, _unitOfWork);

        _usuario = Usuario.Crear("Ana Pérez", "ana@ejemplo.com", _hasher.Hashear("Antigua123"), _reloj.Ahora);
        _usuarios.Usuarios.Add(_usuario);
    }

    private void CrearTokenVigente(string token = TokenValido)
    {
        _tokens.Tokens.Add(TokenRecuperacion.Crear(_usuario.Id, _generador.CalcularHash(token), _reloj.Ahora));
    }

    [Fact]
    public async Task Cambia_la_contrasena_con_un_token_vigente()
    {
        CrearTokenVigente();

        await _casoDeUso.EjecutarAsync(new RestablecerContrasenaSolicitud(TokenValido, "NuevaClave456"), default);

        Assert.Equal(_hasher.Hashear("NuevaClave456"), _usuario.PasswordHash);
        Assert.Equal(1, _unitOfWork.GuardadoCount);
    }

    [Fact]
    public async Task Marca_el_token_como_usado()
    {
        CrearTokenVigente();

        await _casoDeUso.EjecutarAsync(new RestablecerContrasenaSolicitud(TokenValido, "NuevaClave456"), default);

        var token = Assert.Single(_tokens.Tokens);
        Assert.Equal(_reloj.Ahora, token.UsadoEn);
    }

    [Fact]
    public async Task Un_token_no_se_puede_usar_dos_veces()
    {
        CrearTokenVigente();
        await _casoDeUso.EjecutarAsync(new RestablecerContrasenaSolicitud(TokenValido, "NuevaClave456"), default);

        await Assert.ThrowsAsync<TokenInvalidoException>(() =>
            _casoDeUso.EjecutarAsync(new RestablecerContrasenaSolicitud(TokenValido, "OtraClave789"), default));

        Assert.Equal(_hasher.Hashear("NuevaClave456"), _usuario.PasswordHash);
    }

    [Fact]
    public async Task Rechaza_un_token_caducado_sin_cambiar_la_contrasena()
    {
        CrearTokenVigente();
        _reloj.Ahora = _reloj.Ahora.AddMinutes(61);

        await Assert.ThrowsAsync<TokenInvalidoException>(() =>
            _casoDeUso.EjecutarAsync(new RestablecerContrasenaSolicitud(TokenValido, "NuevaClave456"), default));

        Assert.Equal(_hasher.Hashear("Antigua123"), _usuario.PasswordHash);
        Assert.Equal(0, _unitOfWork.GuardadoCount);
    }

    [Fact]
    public async Task Rechaza_un_token_desconocido()
    {
        CrearTokenVigente();

        await Assert.ThrowsAsync<TokenInvalidoException>(() =>
            _casoDeUso.EjecutarAsync(new RestablecerContrasenaSolicitud("token-inventado", "NuevaClave456"), default));

        Assert.Equal(_hasher.Hashear("Antigua123"), _usuario.PasswordHash);
    }

    [Fact]
    public async Task Rechaza_una_contrasena_nueva_demasiado_corta_sin_consumir_el_token()
    {
        CrearTokenVigente();

        await Assert.ThrowsAsync<DominioException>(() =>
            _casoDeUso.EjecutarAsync(new RestablecerContrasenaSolicitud(TokenValido, "corta"), default));

        var token = Assert.Single(_tokens.Tokens);
        Assert.Null(token.UsadoEn);
        Assert.Equal(_hasher.Hashear("Antigua123"), _usuario.PasswordHash);
    }
}
