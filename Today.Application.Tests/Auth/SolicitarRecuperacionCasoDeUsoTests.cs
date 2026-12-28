using Today.Application.Auth.SolicitarRecuperacion;
using Today.Application.Tests.Fakes;
using Today.Domain.Usuarios;

namespace Today.Application.Tests.Auth;

public class SolicitarRecuperacionCasoDeUsoTests
{
    private readonly FakeUsuarioRepository _usuarios = new();
    private readonly FakeTokenRecuperacionRepository _tokens = new();
    private readonly FakeGeneradorTokenRecuperacion _generador = new();
    private readonly FakeEmailSender _emailSender = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeReloj _reloj = new();
    private readonly SolicitarRecuperacionCasoDeUso _casoDeUso;

    public SolicitarRecuperacionCasoDeUsoTests()
    {
        _casoDeUso = new SolicitarRecuperacionCasoDeUso(
            _usuarios, _tokens, _generador, _emailSender, _reloj, _unitOfWork);

        _usuarios.Usuarios.Add(Usuario.Crear("Ana Pérez", "ana@ejemplo.com", "HASH(x)", _reloj.Ahora));
    }

    [Fact]
    public async Task Envia_el_correo_con_el_token_y_guarda_solo_su_hash()
    {
        await _casoDeUso.EjecutarAsync(new SolicitarRecuperacionSolicitud("ana@ejemplo.com"), default);

        var envio = Assert.Single(_emailSender.Envios);
        Assert.Equal("ana@ejemplo.com", envio.Destinatario);
        Assert.Equal(FakeGeneradorTokenRecuperacion.TokenPlano, envio.Token);

        var token = Assert.Single(_tokens.Tokens);
        Assert.Equal(_generador.CalcularHash(envio.Token), token.TokenHash);
        Assert.NotEqual(envio.Token, token.TokenHash);
    }

    [Fact]
    public async Task El_token_caduca_a_los_60_minutos()
    {
        await _casoDeUso.EjecutarAsync(new SolicitarRecuperacionSolicitud("ana@ejemplo.com"), default);

        var token = Assert.Single(_tokens.Tokens);
        Assert.Equal(_reloj.Ahora.AddMinutes(60), token.Expira);
        Assert.True(token.EstaVigente(_reloj.Ahora.AddMinutes(59)));
        Assert.False(token.EstaVigente(_reloj.Ahora.AddMinutes(60)));
    }

    [Fact]
    public async Task Con_un_correo_sin_cuenta_termina_sin_error_y_sin_enviar_nada()
    {
        await _casoDeUso.EjecutarAsync(new SolicitarRecuperacionSolicitud("nadie@ejemplo.com"), default);

        Assert.Empty(_emailSender.Envios);
        Assert.Empty(_tokens.Tokens);
        Assert.Equal(0, _unitOfWork.GuardadoCount);
    }

    [Fact]
    public async Task Con_un_correo_invalido_termina_sin_error_y_sin_enviar_nada()
    {
        await _casoDeUso.EjecutarAsync(new SolicitarRecuperacionSolicitud("no-es-correo"), default);

        Assert.Empty(_emailSender.Envios);
        Assert.Empty(_tokens.Tokens);
    }
}
