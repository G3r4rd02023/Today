using Today.Domain.Pedidos;
using Today.Domain.Tiendas;

namespace Today.Application.Abstracciones;

public interface IMensajeCobroBuilder
{
    string Construir(Pedido pedido, Tienda tienda);

    string ConstruirCodificadoParaUrl(Pedido pedido, Tienda tienda);
}
