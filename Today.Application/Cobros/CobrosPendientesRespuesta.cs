using Today.Application.Pedidos;

namespace Today.Application.Cobros;

public sealed record ResumenCobrosRespuesta(
    decimal Total,
    int Cantidad);

public sealed record CobrosPendientesRespuesta(
    IReadOnlyList<PedidoRespuesta> Pedidos);
