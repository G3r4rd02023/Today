using Today.Application.Abstracciones;
using Today.Application.Excepciones;
using Today.Domain.Usuarios;

namespace Today.Application.Auth.IniciarSesion;

public sealed record IniciarSesionSolicitud(string Email, string Contrasena);

public sealed class IniciarSesionCasoDeUso(
    IUsuarioRepository usuarios,
    IHasher hasher,
    IGeneradorTokenAcceso generadorToken)
{
    public async Task<SesionRespuesta> EjecutarAsync(IniciarSesionSolicitud solicitud, CancellationToken ct)
    {
        if (!Email.TryCrear(solicitud.Email, out var email) || string.IsNullOrEmpty(solicitud.Contrasena))
        {
            throw new CredencialesInvalidasException();
        }

        var usuario = await usuarios.ObtenerPorEmailAsync(email!.Valor, ct);

        if (usuario is null || !hasher.Verificar(solicitud.Contrasena, usuario.PasswordHash))
        {
            throw new CredencialesInvalidasException();
        }

        var token = generadorToken.Generar(usuario);

        return new SesionRespuesta(token.Valor, token.ExpiraEn, usuario.Id, usuario.Nombre, usuario.Email.Valor);
    }
}
