using Today.Application.Abstracciones;
using Today.Domain.Tiendas;

namespace Today.Application.Tests.Fakes;

public sealed class FakeTiendaRepository : ITiendaRepository
{
    public List<Tienda> Tiendas { get; } = [];

    public HashSet<Guid> TiendasConPedidos { get; } = [];

    public Task<Tienda?> ObtenerPorUsuarioIdAsync(Guid usuarioId, CancellationToken ct) =>
        Task.FromResult(Tiendas.FirstOrDefault(t => t.UsuarioId == usuarioId));

    public Task<bool> ExistePorUsuarioIdAsync(Guid usuarioId, CancellationToken ct) =>
        Task.FromResult(Tiendas.Any(t => t.UsuarioId == usuarioId));

    public Task<bool> TienePedidosAsync(Guid tiendaId, CancellationToken ct) =>
        Task.FromResult(TiendasConPedidos.Contains(tiendaId));

    public Task AgregarAsync(Tienda tienda, CancellationToken ct)
    {
        Tiendas.Add(tienda);
        return Task.CompletedTask;
    }
}
