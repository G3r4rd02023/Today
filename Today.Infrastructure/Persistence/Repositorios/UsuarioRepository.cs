using Microsoft.EntityFrameworkCore;
using Today.Application.Abstracciones;
using Today.Domain.Usuarios;

namespace Today.Infrastructure.Persistence.Repositorios;

public sealed class UsuarioRepository(TodayDbContext contexto) : IUsuarioRepository
{
    public Task<Usuario?> ObtenerPorIdAsync(Guid id, CancellationToken ct) =>
        contexto.Usuarios.FirstOrDefaultAsync(u => u.Id == id, ct);

    public Task<Usuario?> ObtenerPorEmailAsync(string email, CancellationToken ct) =>
        contexto.Usuarios.FirstOrDefaultAsync(u => u.Email.Valor == email, ct);

    public Task<bool> ExisteEmailAsync(string email, CancellationToken ct) =>
        contexto.Usuarios.AnyAsync(u => u.Email.Valor == email, ct);

    public async Task AgregarAsync(Usuario usuario, CancellationToken ct)
    {
        await contexto.Usuarios.AddAsync(usuario, ct);
    }
}
