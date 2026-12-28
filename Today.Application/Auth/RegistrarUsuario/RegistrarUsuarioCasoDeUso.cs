using Today.Application.Abstracciones;
using Today.Application.Excepciones;
using Today.Domain.Usuarios;

namespace Today.Application.Auth.RegistrarUsuario;

public sealed record RegistrarUsuarioSolicitud(string Nombre, string Email, string Contrasena);

public sealed class RegistrarUsuarioCasoDeUso(
    IUsuarioRepository usuarios,
    IHasher hasher,
    IGeneradorTokenAcceso generadorToken,
    IReloj reloj,
    IUnitOfWork unitOfWork)
{
    public async Task<SesionRespuesta> EjecutarAsync(RegistrarUsuarioSolicitud solicitud, CancellationToken ct)
    {
        PoliticaContrasena.Validar(solicitud.Contrasena);
        var email = Email.Crear(solicitud.Email);

        if (await usuarios.ExisteEmailAsync(email.Valor, ct))
        {
            throw new ConflictoException("Ya existe una cuenta con ese correo electrónico.");
        }

        var usuario = Usuario.Crear(
            solicitud.Nombre,
            email.Valor,
            hasher.Hashear(solicitud.Contrasena),
            reloj.Ahora);

        await usuarios.AgregarAsync(usuario, ct);
        await unitOfWork.GuardarCambiosAsync(ct);

        var token = generadorToken.Generar(usuario);

        return new SesionRespuesta(token.Valor, token.ExpiraEn, usuario.Id, usuario.Nombre, usuario.Email.Valor);
    }
}
