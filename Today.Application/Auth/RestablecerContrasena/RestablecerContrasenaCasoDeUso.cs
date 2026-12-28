using Today.Application.Abstracciones;
using Today.Application.Excepciones;
using Today.Domain.Usuarios;

namespace Today.Application.Auth.RestablecerContrasena;

public sealed record RestablecerContrasenaSolicitud(string Token, string NuevaContrasena);

public sealed class RestablecerContrasenaCasoDeUso(
    IUsuarioRepository usuarios,
    ITokenRecuperacionRepository tokens,
    IHasher hasher,
    IGeneradorTokenRecuperacion generadorToken,
    IReloj reloj,
    IUnitOfWork unitOfWork)
{
    public async Task EjecutarAsync(RestablecerContrasenaSolicitud solicitud, CancellationToken ct)
    {
        PoliticaContrasena.Validar(solicitud.NuevaContrasena);

        var ahora = reloj.Ahora;
        var tokenEntidad = await tokens.ObtenerPorHashAsync(generadorToken.CalcularHash(solicitud.Token), ct);

        if (tokenEntidad is null || !tokenEntidad.EstaVigente(ahora))
        {
            throw new TokenInvalidoException();
        }

        var usuario = await usuarios.ObtenerPorIdAsync(tokenEntidad.UsuarioId, ct);

        if (usuario is null)
        {
            throw new TokenInvalidoException();
        }

        usuario.CambiarContrasena(hasher.Hashear(solicitud.NuevaContrasena));
        tokenEntidad.Consumir(ahora);

        await unitOfWork.GuardarCambiosAsync(ct);
    }
}
