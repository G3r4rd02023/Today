using Microsoft.EntityFrameworkCore;
using Today.Application.Abstracciones;
using Today.Domain.Tiendas;

namespace Today.Infrastructure.Persistence.Repositorios;

public sealed class TiendaRepository(TodayDbContext contexto) : ITiendaRepository
{
    public Task<Tienda?> ObtenerPorUsuarioIdAsync(Guid usuarioId, CancellationToken ct) =>
        contexto.Tiendas.FirstOrDefaultAsync(t => t.UsuarioId == usuarioId, ct);

    public Task<bool> ExistePorUsuarioIdAsync(Guid usuarioId, CancellationToken ct) =>
        contexto.Tiendas.AnyAsync(t => t.UsuarioId == usuarioId, ct);

    // TODO(feature_003): consultar la tabla de pedidos cuando exista.
    public Task<bool> TienePedidosAsync(Guid tiendaId, CancellationToken ct) =>
        Task.FromResult(false);

    public async Task AgregarAsync(Tienda tienda, CancellationToken ct)
    {
        await contexto.Tiendas.AddAsync(tienda, ct);
    }
}
