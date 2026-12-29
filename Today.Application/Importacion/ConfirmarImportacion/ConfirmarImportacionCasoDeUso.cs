using Today.Application.Abstracciones;
using Today.Application.Pedidos;
using Today.Application.Tiendas;
using Today.Domain.Excepciones;
using Today.Domain.Pedidos;

namespace Today.Application.Importacion.ConfirmarImportacion;

public sealed record ConfirmarImportacionRespuesta(
    int Cantidad,
    IReadOnlyList<PedidoRespuesta> Pedidos);

public sealed class ConfirmarImportacionCasoDeUso(
    ITiendaRepository tiendas,
    IPedidoRepository pedidos,
    IReloj reloj,
    IUnitOfWork unitOfWork)
{
    public async Task<ConfirmarImportacionRespuesta> EjecutarAsync(
        Guid usuarioId,
        IReadOnlyCollection<FilaPedidoImportacion> filas,
        CancellationToken ct)
    {
        if (filas.Count == 0)
        {
            throw new DominioException(
                "Debes seleccionar al menos una fila válida para importar.");
        }

        var tienda = await tiendas.ObtenerTiendaDeUsuarioAsync(usuarioId, ct);
        var creados = filas
            .Select(fila => Pedido.Crear(
                tienda.Id,
                fila.Cliente,
                fila.Telefono,
                fila.Monto,
                fila.Estado,
                fila.FechaEntrega,
                null,
                OrigenPedido.Excel,
                reloj.Ahora))
            .ToList();

        await unitOfWork.EjecutarEnTransaccionAsync(async transaccionCt =>
        {
            await pedidos.AgregarTodosAsync(creados, transaccionCt);
            await unitOfWork.GuardarCambiosAsync(transaccionCt);
        }, ct);

        return new ConfirmarImportacionRespuesta(
            creados.Count,
            creados.Select(PedidoRespuesta.Desde).ToList());
    }
}
