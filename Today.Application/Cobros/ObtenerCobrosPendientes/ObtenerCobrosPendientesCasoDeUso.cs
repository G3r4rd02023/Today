using Today.Application.Abstracciones;
using Today.Application.Pedidos;
using Today.Application.Tiendas;

namespace Today.Application.Cobros.ObtenerCobrosPendientes;

public sealed class ObtenerCobrosPendientesCasoDeUso(
    ITiendaRepository tiendas,
    IPedidoRepository pedidos)
{
    public async Task<CobrosPendientesRespuesta> EjecutarAsync(
        Guid usuarioId,
        OrdenCobrosPendientes orden,
        CancellationToken ct)
    {
        var tienda = await tiendas.ObtenerTiendaDeUsuarioAsync(usuarioId, ct);
        var encontrados = await pedidos.ListarPendientesAsync(tienda.Id, orden, ct);

        return new CobrosPendientesRespuesta(
            encontrados.Select(PedidoRespuesta.Desde).ToList());
    }
}
