using Today.Domain.Tiendas;

namespace Today.Application.Abstracciones;

public interface ITiendaRepository
{
    Task<Tienda?> ObtenerPorUsuarioIdAsync(Guid usuarioId, CancellationToken ct);

    Task<bool> ExistePorUsuarioIdAsync(Guid usuarioId, CancellationToken ct);

    // Incluye los pedidos con borrado lógico: sus montos siguen registrados en la moneda original.
    Task<bool> TienePedidosAsync(Guid tiendaId, CancellationToken ct);

    Task AgregarAsync(Tienda tienda, CancellationToken ct);
}
