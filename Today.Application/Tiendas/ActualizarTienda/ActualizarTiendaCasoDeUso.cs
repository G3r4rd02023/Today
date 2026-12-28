using Today.Application.Abstracciones;
using Today.Application.Excepciones;

namespace Today.Application.Tiendas.ActualizarTienda;

public sealed record ActualizarTiendaSolicitud(string Nombre, string Moneda, string TelefonoWhatsapp, string? Rubro);

public sealed class ActualizarTiendaCasoDeUso(ITiendaRepository tiendas, IUnitOfWork unitOfWork)
{
    public async Task<TiendaRespuesta> EjecutarAsync(
        Guid usuarioId,
        ActualizarTiendaSolicitud solicitud,
        CancellationToken ct)
    {
        var tienda = await tiendas.ObtenerPorUsuarioIdAsync(usuarioId, ct)
            ?? throw new NoEncontradoException("Todavía no tienes una tienda configurada.");

        var moneda = MonedaParser.Parsear(solicitud.Moneda);

        // La regla se comprueba antes de mutar la entidad para no dejarla modificada si hay conflicto.
        if (moneda != tienda.Moneda && await tiendas.TienePedidosAsync(tienda.Id, ct))
        {
            throw new ConflictoException(
                "No puedes cambiar la moneda porque la tienda ya tiene pedidos.");
        }

        tienda.ActualizarDatos(solicitud.Nombre, solicitud.TelefonoWhatsapp, solicitud.Rubro);
        tienda.CambiarMoneda(moneda);

        await unitOfWork.GuardarCambiosAsync(ct);

        return TiendaRespuesta.Desde(tienda);
    }
}
