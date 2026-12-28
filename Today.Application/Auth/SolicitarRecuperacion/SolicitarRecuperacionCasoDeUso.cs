using Today.Application.Abstracciones;
using Today.Domain.Usuarios;

namespace Today.Application.Auth.SolicitarRecuperacion;

public sealed record SolicitarRecuperacionSolicitud(string Email);

public sealed class SolicitarRecuperacionCasoDeUso(
    IUsuarioRepository usuarios,
    ITokenRecuperacionRepository tokens,
    IGeneradorTokenRecuperacion generadorToken,
    IEmailSender emailSender,
    IReloj reloj,
    IUnitOfWork unitOfWork)
{
    // Siempre completa sin error para no revelar si el correo tiene cuenta.
    public async Task EjecutarAsync(SolicitarRecuperacionSolicitud solicitud, CancellationToken ct)
    {
        if (!Email.TryCrear(solicitud.Email, out var email))
        {
            return;
        }

        var usuario = await usuarios.ObtenerPorEmailAsync(email!.Valor, ct);

        if (usuario is null)
        {
            return;
        }

        var token = generadorToken.Generar();
        var tokenEntidad = TokenRecuperacion.Crear(usuario.Id, generadorToken.CalcularHash(token), reloj.Ahora);

        await tokens.AgregarAsync(tokenEntidad, ct);
        await unitOfWork.GuardarCambiosAsync(ct);

        await emailSender.EnviarRecuperacionContrasenaAsync(usuario.Email.Valor, usuario.Nombre, token, ct);
    }
}
