using Today.Application.Abstracciones;
using Today.Application.Tiendas;

namespace Today.Application.Pedidos.EliminarPedido;

public sealed class EliminarPedidoCasoDeUso(
    ITiendaRepository tiendas,
    IPedidoRepository pedidos,
    IReloj reloj,
    IUnitOfWork unitOfWork)
{
    public async Task EjecutarAsync(Guid usuarioId, Guid pedidoId, CancellationToken ct)
    {
        var tienda = await tiendas.ObtenerTiendaDeUsuarioAsync(usuarioId, ct);
        var pedido = await pedidos.ObtenerPedidoDeTiendaAsync(tienda.Id, pedidoId, ct);

        // Borrado lógico: el pedido y su historial se conservan en la base de datos.
        pedido.Eliminar(reloj.Ahora);

        await unitOfWork.GuardarCambiosAsync(ct);
    }
}
