using Today.Domain.Usuarios;

namespace Today.Application.Abstracciones;

public interface IUsuarioRepository
{
    Task<Usuario?> ObtenerPorIdAsync(Guid id, CancellationToken ct);

    Task<Usuario?> ObtenerPorEmailAsync(string email, CancellationToken ct);

    Task<bool> ExisteEmailAsync(string email, CancellationToken ct);

    Task AgregarAsync(Usuario usuario, CancellationToken ct);
}
