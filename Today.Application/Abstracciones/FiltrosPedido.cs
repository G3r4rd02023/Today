using Today.Domain.Pedidos;

namespace Today.Application.Abstracciones;

/// <summary>
/// Filtros ya validados para listar pedidos. <see cref="Texto"/> llega recortado o nulo;
/// la búsqueda debe coincidir por nombre de cliente o teléfono sin distinguir mayúsculas ni acentos.
/// </summary>
public sealed record FiltrosPedido(
    EstadoPedido? Estado,
    DateOnly? Desde,
    DateOnly? Hasta,
    string? Texto);
