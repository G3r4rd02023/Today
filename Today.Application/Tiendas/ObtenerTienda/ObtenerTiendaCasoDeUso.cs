using Today.Application.Abstracciones;
using Today.Application.Excepciones;

namespace Today.Application.Tiendas.ObtenerTienda;

public sealed class ObtenerTiendaCasoDeUso(ITiendaRepository tiendas)
{
    public async Task<TiendaRespuesta> EjecutarAsync(Guid usuarioId, CancellationToken ct)
    {
        var tienda = await tiendas.ObtenerPorUsuarioIdAsync(usuarioId, ct)
            ?? throw new NoEncontradoException("Todavía no tienes una tienda configurada.");

        return TiendaRespuesta.Desde(tienda);
    }
}
