using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Today.Application.Abstracciones;
using Today.Application.Cobros;
using Today.Domain.Pedidos;

namespace Today.Infrastructure.Persistence.Repositorios;

public sealed class PedidoRepository(TodayDbContext contexto) : IPedidoRepository
{
    public Task<Pedido?> ObtenerPorIdAsync(Guid tiendaId, Guid pedidoId, CancellationToken ct) =>
        contexto.Pedidos.FirstOrDefaultAsync(
            p => p.Id == pedidoId && p.TiendaId == tiendaId && p.EliminadoEn == null,
            ct);

    public async Task AgregarAsync(Pedido pedido, CancellationToken ct)
    {
        await contexto.Pedidos.AddAsync(pedido, ct);
    }

    public async Task AgregarTodosAsync(
        IReadOnlyCollection<Pedido> pedidos,
        CancellationToken ct)
    {
        await contexto.Pedidos.AddRangeAsync(pedidos, ct);
    }

    public async Task AgregarHistorialAsync(HistorialEstadoPedido historial, CancellationToken ct)
    {
        await contexto.HistorialesEstadoPedido.AddAsync(historial, ct);
    }

    public async Task<IReadOnlyList<HistorialEstadoPedido>> ListarHistorialAsync(Guid pedidoId, CancellationToken ct) =>
        await contexto.HistorialesEstadoPedido
            .AsNoTracking()
            .Where(h => h.PedidoId == pedidoId)
            .OrderBy(h => h.Fecha)
            .ThenBy(h => h.Id)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Pedido>> ListarDelDiaAsync(
        Guid tiendaId,
        DateOnly fecha,
        CancellationToken ct) =>
        await contexto.Pedidos
            .AsNoTracking()
            .Where(p => p.TiendaId == tiendaId
                && p.FechaEntrega == fecha
                && p.EliminadoEn == null)
            .OrderBy(p => p.Estado == EstadoPedido.Pendiente
                ? 0
                : p.Estado == EstadoPedido.Pagado
                    ? 1
                    : 2)
            .ThenBy(p => p.ClienteNombre)
            .ThenBy(p => p.Id)
            .ToListAsync(ct);

    public async Task<(decimal Total, int Cantidad)> ObtenerResumenPendientesAsync(
        Guid tiendaId,
        CancellationToken ct)
    {
        var resumen = await contexto.Pedidos
            .AsNoTracking()
            .Where(p => p.TiendaId == tiendaId
                && p.Estado == EstadoPedido.Pendiente
                && p.EliminadoEn == null)
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Total = g.Sum(p => p.Monto),
                Cantidad = g.Count(),
            })
            .FirstOrDefaultAsync(ct);

        return resumen is null ? (0m, 0) : (resumen.Total, resumen.Cantidad);
    }

    public async Task<IReadOnlyList<Pedido>> ListarPendientesAsync(
        Guid tiendaId,
        OrdenCobrosPendientes orden,
        CancellationToken ct)
    {
        var consulta = contexto.Pedidos
            .AsNoTracking()
            .Where(p => p.TiendaId == tiendaId
                && p.Estado == EstadoPedido.Pendiente
                && p.EliminadoEn == null);

        return orden switch
        {
            OrdenCobrosPendientes.Antiguedad => await consulta
                .OrderBy(p => p.CreadoEn)
                .ThenBy(p => p.Id)
                .ToListAsync(ct),
            OrdenCobrosPendientes.Entrega => await consulta
                .OrderBy(p => p.FechaEntrega)
                .ThenBy(p => p.CreadoEn)
                .ThenBy(p => p.Id)
                .ToListAsync(ct),
            _ => throw new ArgumentOutOfRangeException(nameof(orden), orden, "El orden de cobros no es válido."),
        };
    }

    public async Task<(IReadOnlyList<Pedido> Pedidos, int Total)> ListarAsync(
        Guid tiendaId,
        FiltrosPedido filtros,
        int pagina,
        int tamanoPagina,
        CancellationToken ct)
    {
        var consulta = contexto.Pedidos
            .AsNoTracking()
            .Where(p => p.TiendaId == tiendaId && p.EliminadoEn == null);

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
            // La búsqueda sin distinguir acentos ni mayúsculas no es portable entre SQL Server
            // y SQLite, así que el filtro por texto se aplica en memoria sobre los pedidos que
            // ya cumplen los filtros resueltos en la base de datos.
            var candidatos = await consulta.ToListAsync(ct);
            var coincidencias = FiltrarPorTexto(candidatos, texto)
                .OrderByDescending(p => p.CreadoEn)
                .ThenBy(p => p.Id)
                .ToList();

            return (Paginar(coincidencias, pagina, tamanoPagina), coincidencias.Count);
        }

        var total = await consulta.CountAsync(ct);
        var pedidos = await consulta
            .OrderByDescending(p => p.CreadoEn)
            .ThenBy(p => p.Id)
            .Skip((pagina - 1) * tamanoPagina)
            .Take(tamanoPagina)
            .ToListAsync(ct);

        return (pedidos, total);
    }

    private static IReadOnlyList<Pedido> Paginar(IReadOnlyList<Pedido> pedidos, int pagina, int tamanoPagina) =>
        pedidos.Skip((pagina - 1) * tamanoPagina).Take(tamanoPagina).ToList();

    private static IEnumerable<Pedido> FiltrarPorTexto(IEnumerable<Pedido> pedidos, string texto)
    {
        var textoNormalizado = NormalizarTextoSinAcentos(texto);
        var digitos = ExtraerDigitos(texto);

        return pedidos.Where(p =>
            NormalizarTextoSinAcentos(p.ClienteNombre).Contains(textoNormalizado, StringComparison.Ordinal)
            || (digitos.Length > 0 && p.Telefono.Valor.Contains(digitos, StringComparison.Ordinal)));
    }

    private static string NormalizarTextoSinAcentos(string texto)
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

    // Permite buscar por teléfono aunque el usuario escriba separadores (+52 55 1234-5678).
    private static string ExtraerDigitos(string texto)
    {
        var constructor = new StringBuilder(texto.Length);

        foreach (var caracter in texto)
        {
            if (char.IsAsciiDigit(caracter))
            {
                constructor.Append(caracter);
            }
        }

        return constructor.ToString();
    }
}
