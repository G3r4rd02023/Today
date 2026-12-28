using System.Globalization;
using System.Text;
using Today.Application.Abstracciones;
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

    public Task AgregarHistorialAsync(HistorialEstadoPedido historial, CancellationToken ct)
    {
        Historiales.Add(historial);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<HistorialEstadoPedido>> ListarHistorialAsync(Guid pedidoId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<HistorialEstadoPedido>>(
            Historiales.Where(h => h.PedidoId == pedidoId).OrderBy(h => h.Fecha).ToList());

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
