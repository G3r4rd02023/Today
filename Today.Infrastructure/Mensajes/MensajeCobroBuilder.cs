using System.Globalization;
using Today.Application.Abstracciones;
using Today.Domain.Pedidos;
using Today.Domain.Tiendas;

namespace Today.Infrastructure.Mensajes;

public sealed class MensajeCobroBuilder : IMensajeCobroBuilder
{
    private static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("es-MX");

    public string Construir(Pedido pedido, Tienda tienda)
    {
        var monto = $"{tienda.Moneda} {pedido.Monto.ToString("N2", Cultura)}";
        var fecha = pedido.FechaEntrega.ToString("d 'de' MMMM 'de' yyyy", Cultura);

        return
            $"Hola {pedido.ClienteNombre}, te escribo de {tienda.Nombre} para recordarte " +
            $"tu pedido por un monto de {monto}, con entrega programada para el {fecha}. ¡Gracias!";
    }

    public string ConstruirCodificadoParaUrl(Pedido pedido, Tienda tienda) =>
        Uri.EscapeDataString(Construir(pedido, tienda));
}
