using System.Globalization;
using System.Text;
using Today.Application.Abstracciones;
using Today.Application.Cobros;
using Today.Domain.Pedidos;

namespace Today.Application.Tests.Fakes;

public sealed class FakePedidoRepository : IPedidoRepository
{
    public List<Pedido> Pedidos { get; } = [];

    public List<HistorialEstadoPedido> Historiales { get; } = [];

    public int ListarLlamadas { get; private set; }

    public Guid? UltimaTiendaId { get; private set; }

    public FiltrosPedido? UltimosFiltros { get; private set; }

    public int? UltimaPagina { get; private set; }

    public int? UltimoTamanoPagina { get; private set; }

    public Task<Pedido?> ObtenerPorIdAsync(Guid tiendaId, Guid pedidoId, CancellationToken ct) =>
        Task.FromResult(Pedidos.FirstOrDefault(p =>
            p.TiendaId == tiendaId && p.Id == pedidoId && !p.EstaEliminado));

    public Task AgregarAsync(Pedido pedido, CancellationToken ct)
    {
        Pedidos.Add(pedido);
        return Task.CompletedTask;
    }

    public Task AgregarTodosAsync(IReadOnlyCollection<Pedido> pedidos, CancellationToken ct)
    {
        Pedidos.AddRange(pedidos);
        return Task.CompletedTask;
    }

    public Task AgregarHistorialAsync(HistorialEstadoPedido historial, CancellationToken ct)
    {
        Historiales.Add(historial);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<HistorialEstadoPedido>> ListarHistorialAsync(Guid pedidoId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<HistorialEstadoPedido>>(
            Historiales.Where(h => h.PedidoId == pedidoId).OrderBy(h => h.Fecha).ToList());

    public Task<IReadOnlyList<Pedido>> ListarDelDiaAsync(
        Guid tiendaId,
        DateOnly fecha,
        CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Pedido>>(
            Pedidos
                .Where(p => p.TiendaId == tiendaId && p.FechaEntrega == fecha && !p.EstaEliminado)
                .OrderBy(p => p.Estado == EstadoPedido.Pendiente
                    ? 0
                    : p.Estado == EstadoPedido.Pagado
                        ? 1
                        : 2)
                .ThenBy(p => p.ClienteNombre)
                .ThenBy(p => p.Id)
                .ToList());

    public Task<(decimal Total, int Cantidad)> ObtenerResumenPendientesAsync(
        Guid tiendaId,
        CancellationToken ct)
    {
        var pendientes = Pedidos.Where(p =>
            p.TiendaId == tiendaId
            && p.Estado == EstadoPedido.Pendiente
            && !p.EstaEliminado).ToList();

        return Task.FromResult((pendientes.Sum(p => p.Monto), pendientes.Count));
    }

    public Task<IReadOnlyList<Pedido>> ListarPendientesAsync(
        Guid tiendaId,
        OrdenCobrosPendientes orden,
        CancellationToken ct)
    {
        var pendientes = Pedidos
            .Where(p => p.TiendaId == tiendaId
                && p.Estado == EstadoPedido.Pendiente
                && !p.EstaEliminado);

        var ordenados = orden switch
        {
            OrdenCobrosPendientes.Antiguedad => pendientes
                .OrderBy(p => p.CreadoEn)
                .ThenBy(p => p.Id),
            OrdenCobrosPendientes.Entrega => pendientes
                .OrderBy(p => p.FechaEntrega)
                .ThenBy(p => p.CreadoEn)
                .ThenBy(p => p.Id),
            _ => throw new ArgumentOutOfRangeException(nameof(orden), orden, "El orden de cobros no es válido."),
        };

        return Task.FromResult<IReadOnlyList<Pedido>>(ordenados.ToList());
    }

    public Task<(IReadOnlyList<Pedido> Pedidos, int Total)> ListarAsync(
        Guid tiendaId,
        FiltrosPedido filtros,
        int pagina,
        int tamanoPagina,
        CancellationToken ct)
    {
        ListarLlamadas++;
        UltimaTiendaId = tiendaId;
        UltimosFiltros = filtros;
        UltimaPagina = pagina;
        UltimoTamanoPagina = tamanoPagina;

        var consulta = Pedidos.Where(p => p.TiendaId == tiendaId && !p.EstaEliminado);

        if (filtros.Estado is { } estado)
        {
            consulta = consulta.Where(p => p.Estado == estado);
        }

        if (filtros.Desde is { } desde)
        {
            consulta = consulta.Where(p => p.FechaEntrega >= desde);
        }

        if (filtros.Hasta is { } hasta)
        {
            consulta = consulta.Where(p => p.FechaEntrega <= hasta);
        }

        if (filtros.Texto is { Length: > 0 } texto)
        {
            var buscado = Normalizar(texto);
            consulta = consulta.Where(p =>
                Normalizar(p.ClienteNombre).Contains(buscado, StringComparison.Ordinal)
                || p.Telefono.Valor.Contains(buscado, StringComparison.Ordinal));
        }

        var coincidencias = consulta
            .OrderByDescending(p => p.CreadoEn)
            .ThenBy(p => p.Id)
            .ToList();

        var deLaPagina = coincidencias
            .Skip((pagina - 1) * tamanoPagina)
            .Take(tamanoPagina)
            .ToList();

        return Task.FromResult<(IReadOnlyList<Pedido>, int)>((deLaPagina, coincidencias.Count));
    }

    // Misma semántica esperada del repositorio real: sin distinguir mayúsculas ni acentos.
    private static string Normalizar(string texto)
    {
        var descompuesto = texto.Trim().Normalize(NormalizationForm.FormD);
        var constructor = new StringBuilder(descompuesto.Length);

        foreach (var caracter in descompuesto)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(caracter) != UnicodeCategory.NonSpacingMark)
            {
                constructor.Append(char.ToLowerInvariant(caracter));
            }
        }

        return constructor.ToString().Normalize(NormalizationForm.FormC);
    }
}
