using Today.Domain.Tiendas;

namespace Today.Application.Tiendas;

public sealed record TiendaRespuesta(Guid Id, string Nombre, string Moneda, string TelefonoWhatsapp, string? Rubro)
{
    public static TiendaRespuesta Desde(Tienda tienda) =>
        new(tienda.Id, tienda.Nombre, tienda.Moneda.ToString(), tienda.TelefonoWhatsapp.Valor, tienda.Rubro);
}
