using Today.Application.Abstracciones;
using Today.Application.Tiendas;
using Today.Domain.Excepciones;
using Today.Domain.Pedidos;

namespace Today.Application.Pedidos.ListarPedidos;

/// <summary>
/// Filtros y paginación para listar pedidos de la tienda del usuario.
/// <see cref="Estado"/> nulo, vacío o "Todos" no filtra por estado;
/// <see cref="Desde"/> y <see cref="Hasta"/> son inclusivos y filtran por fecha de entrega;
/// <see cref="Texto"/> busca por nombre de cliente o teléfono.
/// </summary>
public sealed record ListarPedidosSolicitud(
    string? Estado = null,
    DateOnly? Desde = null,
    DateOnly? Hasta = null,
    string? Texto = null,
    int? Pagina = null,
    int? TamanoPagina = null);

public sealed class ListarPedidosCasoDeUso(ITiendaRepository tiendas, IPedidoRepository pedidos)
{
    public const int PaginaPorDefecto = 1;
    public const int TamanoPaginaPorDefecto = 20;
    public const int TamanoPaginaMaximo = 100;
    public const int LongitudMaximaTexto = 100;

    public async Task<ListaPedidosRespuesta> EjecutarAsync(
        Guid usuarioId,
        ListarPedidosSolicitud solicitud,
        CancellationToken ct)
    {
        var tienda = await tiendas.ObtenerTiendaDeUsuarioAsync(usuarioId, ct);

        var filtros = ConstruirFiltros(solicitud);
        var pagina = solicitud.Pagina ?? PaginaPorDefecto;
        var tamanoPagina = solicitud.TamanoPagina ?? TamanoPaginaPorDefecto;

        if (pagina < 1)
        {
            throw new DominioException("La página debe ser mayor o igual a 1.");
        }

        if (tamanoPagina < 1 || tamanoPagina > TamanoPaginaMaximo)
        {
            throw new DominioException(
                $"El tamaño de página debe estar entre 1 y {TamanoPaginaMaximo}.");
        }

        var (encontrados, total) = await pedidos.ListarAsync(tienda.Id, filtros, pagina, tamanoPagina, ct);

        var totalPaginas = total == 0
            ? 0
            : (int)Math.Ceiling(total / (double)tamanoPagina);

        return new ListaPedidosRespuesta(
            encontrados.Select(PedidoRespuesta.Desde).ToList(),
            pagina,
            tamanoPagina,
            total,
            totalPaginas);
    }

    private static FiltrosPedido ConstruirFiltros(ListarPedidosSolicitud solicitud)
    {
        var estado = ParsearFiltroEstado(solicitud.Estado);

        if (solicitud.Desde is { } desde && solicitud.Hasta is { } hasta && desde > hasta)
        {
            throw new DominioException("La fecha 'desde' no puede ser posterior a la fecha 'hasta'.");
        }

        var texto = solicitud.Texto?.Trim();
        if (texto is { Length: 0 })
        {
            texto = null;
        }

        if (texto is { Length: > LongitudMaximaTexto })
        {
            throw new DominioException($"La búsqueda no puede superar {LongitudMaximaTexto} caracteres.");
        }

        return new FiltrosPedido(estado, solicitud.Desde, solicitud.Hasta, texto);
    }

    private static EstadoPedido? ParsearFiltroEstado(string? texto)
    {
        var limpio = texto?.Trim();
        if (string.IsNullOrEmpty(limpio) || string.Equals(limpio, "Todos", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return EstadoPedidoParser.Parsear(limpio);
    }
}
