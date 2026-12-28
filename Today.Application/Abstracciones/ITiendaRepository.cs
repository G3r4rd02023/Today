using Today.Domain.Tiendas;

namespace Today.Application.Abstracciones;

public interface ITiendaRepository
{
    Task<Tienda?> ObtenerPorUsuarioIdAsync(Guid usuarioId, CancellationToken ct);

    Task<bool> ExistePorUsuarioIdAsync(Guid usuarioId, CancellationToken ct);

    // Hasta que exista la tabla de pedidos (feature_003) la implementación devuelve false.
    Task<bool> TienePedidosAsync(Guid tiendaId, CancellationToken ct);

    Task AgregarAsync(Tienda tienda, CancellationToken ct);
}
