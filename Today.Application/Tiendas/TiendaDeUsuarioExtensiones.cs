using Today.Application.Abstracciones;
using Today.Application.Excepciones;
using Today.Domain.Tiendas;

namespace Today.Application.Tiendas;

internal static class TiendaDeUsuarioExtensiones
{
    public static async Task<Tienda> ObtenerTiendaDeUsuarioAsync(
        this ITiendaRepository tiendas,
        Guid usuarioId,
        CancellationToken ct)
    {
        return await tiendas.ObtenerPorUsuarioIdAsync(usuarioId, ct)
            ?? throw new NoEncontradoException("Todavía no tienes una tienda configurada.");
    }
}
