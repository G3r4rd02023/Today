using Today.Application.Abstracciones;
using Today.Application.Excepciones;
using Today.Domain.Tiendas;

namespace Today.Application.Tiendas.CrearTienda;

public sealed record CrearTiendaSolicitud(string Nombre, string Moneda, string TelefonoWhatsapp, string? Rubro);

public sealed class CrearTiendaCasoDeUso(ITiendaRepository tiendas, IUnitOfWork unitOfWork)
{
    public async Task<TiendaRespuesta> EjecutarAsync(
        Guid usuarioId,
        CrearTiendaSolicitud solicitud,
        CancellationToken ct)
    {
        if (await tiendas.ExistePorUsuarioIdAsync(usuarioId, ct))
        {
            throw new ConflictoException("Ya tienes una tienda configurada.");
        }

        var moneda = MonedaParser.Parsear(solicitud.Moneda);
        var tienda = Tienda.Crear(
            usuarioId,
            solicitud.Nombre,
            moneda,
            solicitud.TelefonoWhatsapp,
            solicitud.Rubro);

        await tiendas.AgregarAsync(tienda, ct);
        await unitOfWork.GuardarCambiosAsync(ct);

        return TiendaRespuesta.Desde(tienda);
    }
}
