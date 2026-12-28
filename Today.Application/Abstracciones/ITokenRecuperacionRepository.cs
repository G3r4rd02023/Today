using Today.Domain.Usuarios;

namespace Today.Application.Abstracciones;

public interface ITokenRecuperacionRepository
{
    Task<TokenRecuperacion?> ObtenerPorHashAsync(string tokenHash, CancellationToken ct);

    Task AgregarAsync(TokenRecuperacion token, CancellationToken ct);
}
