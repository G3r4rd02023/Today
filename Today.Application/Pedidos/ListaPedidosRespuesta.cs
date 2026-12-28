namespace Today.Application.Pedidos;

public sealed record ListaPedidosRespuesta(
    IReadOnlyList<PedidoRespuesta> Pedidos,
    int Pagina,
    int TamanoPagina,
    int Total,
    int TotalPaginas);
