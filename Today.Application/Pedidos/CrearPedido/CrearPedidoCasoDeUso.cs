using Today.Application.Abstracciones;
using Today.Application.Tiendas;
using Today.Domain.Pedidos;

namespace Today.Application.Pedidos.CrearPedido;

/// <summary>
/// Datos para registrar un pedido manual. <see cref="Estado"/> es opcional: si llega nulo o vacío
/// el pedido se crea como <see cref="EstadoPedido.Pendiente"/>.
/// </summary>
public sealed record CrearPedidoSolicitud(
    string Cliente,
    string Telefono,
    decimal Monto,
    DateOnly FechaEntrega,
    string? Notas,
    string? Estado = null);

public sealed class CrearPedidoCasoDeUso(
    ITiendaRepository tiendas,
    IPedidoRepository pedidos,
    IReloj reloj,
    IUnitOfWork unitOfWork)
{
    public async Task<PedidoRespuesta> EjecutarAsync(
        Guid usuarioId,
        CrearPedidoSolicitud solicitud,
        CancellationToken ct)
    {
        var tienda = await tiendas.ObtenerTiendaDeUsuarioAsync(usuarioId, ct);

        var estado = string.IsNullOrWhiteSpace(solicitud.Estado)
            ? EstadoPedido.Pendiente
            : EstadoPedidoParser.Parsear(solicitud.Estado);

        var pedido = Pedido.Crear(
            tienda.Id,
            solicitud.Cliente,
            solicitud.Telefono,
            solicitud.Monto,
            estado,
            solicitud.FechaEntrega,
            solicitud.Notas,
            OrigenPedido.Manual,
            reloj.Ahora);

        await pedidos.AgregarAsync(pedido, ct);
        await unitOfWork.GuardarCambiosAsync(ct);

        return PedidoRespuesta.Desde(pedido);
    }
}
