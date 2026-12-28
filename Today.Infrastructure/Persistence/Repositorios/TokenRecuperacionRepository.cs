using Microsoft.EntityFrameworkCore;
using Today.Application.Abstracciones;
using Today.Domain.Usuarios;

namespace Today.Infrastructure.Persistence.Repositorios;

public sealed class TokenRecuperacionRepository(TodayDbContext contexto) : ITokenRecuperacionRepository
{
    public Task<TokenRecuperacion?> ObtenerPorHashAsync(string tokenHash, CancellationToken ct) =>
        contexto.TokensRecuperacion.FirstOrDefaultAsync(t => t.TokenHash == tokenHash, ct);

    public async Task AgregarAsync(TokenRecuperacion token, CancellationToken ct)
    {
        await contexto.TokensRecuperacion.AddAsync(token, ct);
    }
}
