using Today.Application.Abstracciones;
using Today.Application.Tiendas;

namespace Today.Application.Cobros.ObtenerResumenCobros;

public sealed class ObtenerResumenCobrosCasoDeUso(
    ITiendaRepository tiendas,
    IPedidoRepository pedidos)
{
    public async Task<ResumenCobrosRespuesta> EjecutarAsync(
        Guid usuarioId,
        CancellationToken ct)
    {
        var tienda = await tiendas.ObtenerTiendaDeUsuarioAsync(usuarioId, ct);
        var (total, cantidad) = await pedidos.ObtenerResumenPendientesAsync(tienda.Id, ct);

        return new ResumenCobrosRespuesta(total, cantidad);
    }
}
