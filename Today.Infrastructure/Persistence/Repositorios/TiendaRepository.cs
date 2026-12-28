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

    // Cuenta también los pedidos con borrado lógico: sus montos siguen en la moneda original.
    public Task<bool> TienePedidosAsync(Guid tiendaId, CancellationToken ct) =>
        contexto.Pedidos.AnyAsync(p => p.TiendaId == tiendaId, ct);

    public async Task AgregarAsync(Tienda tienda, CancellationToken ct)
    {
        await contexto.Tiendas.AddAsync(tienda, ct);
    }
}
