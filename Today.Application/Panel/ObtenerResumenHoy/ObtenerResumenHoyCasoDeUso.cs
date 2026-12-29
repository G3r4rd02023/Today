using Today.Application.Abstracciones;
using Today.Application.Excepciones;
using Today.Application.Pedidos;
using Today.Application.Tiendas;

namespace Today.Application.Panel.ObtenerResumenHoy;

public sealed record EntregasHoyRespuesta(
    int Total,
    IReadOnlyList<PedidoRespuesta> Pedidos);

public sealed record ResumenHoyRespuesta(
    EntregasHoyRespuesta EntregasHoy);

public sealed class ObtenerResumenHoyCasoDeUso(
    ITiendaRepository tiendas,
    IPedidoRepository pedidos,
    IReloj reloj)
{
    public async Task<ResumenHoyRespuesta> EjecutarAsync(
        Guid usuarioId,
        CancellationToken ct)
    {
        var tienda = await tiendas.ObtenerTiendaDeUsuarioAsync(usuarioId, ct)
            ?? throw new NoEncontradoException("Todavía no tienes una tienda configurada.");

        var hoy = reloj.ObtenerFechaLocal(tienda.ZonaHorariaId);
        var entregas = await pedidos.ListarDelDiaAsync(tienda.Id, hoy, ct);

        return new ResumenHoyRespuesta(
            new EntregasHoyRespuesta(
                entregas.Count,
                entregas.Select(PedidoRespuesta.Desde).ToList()));
    }
}
