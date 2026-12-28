using Today.Application.Abstracciones;
using Today.Application.Tiendas;

namespace Today.Application.Pedidos.ActualizarPedido;

public sealed record ActualizarPedidoSolicitud(
    string Cliente,
    string Telefono,
    decimal Monto,
    DateOnly FechaEntrega,
    string? Notas);

public sealed class ActualizarPedidoCasoDeUso(
    ITiendaRepository tiendas,
    IPedidoRepository pedidos,
    IUnitOfWork unitOfWork)
{
    public async Task<PedidoRespuesta> EjecutarAsync(
        Guid usuarioId,
        Guid pedidoId,
        ActualizarPedidoSolicitud solicitud,
        CancellationToken ct)
    {
        var tienda = await tiendas.ObtenerTiendaDeUsuarioAsync(usuarioId, ct);
        var pedido = await pedidos.ObtenerPedidoDeTiendaAsync(tienda.Id, pedidoId, ct);

        // ActualizarDatos valida todos los campos antes de asignar, así que un error no deja cambios parciales.
        pedido.ActualizarDatos(
            solicitud.Cliente,
            solicitud.Telefono,
            solicitud.Monto,
            solicitud.FechaEntrega,
            solicitud.Notas);

        await unitOfWork.GuardarCambiosAsync(ct);

        return PedidoRespuesta.Desde(pedido);
    }
}
