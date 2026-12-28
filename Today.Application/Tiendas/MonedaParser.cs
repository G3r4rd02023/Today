using Today.Domain.Excepciones;
using Today.Domain.Tiendas;

namespace Today.Application.Tiendas;

// Acepta sólo los códigos ISO en mayúsculas de la lista cerrada. Enum.TryParse
// por sí solo aceptaría también valores numéricos ("1") o combinaciones de banderas,
// así que se exige que el texto sea alfabético y que el valor esté definido.
internal static class MonedaParser
{
    // Se genera desde el enum para que no quede desincronizado si cambia la lista.
    public static string MensajeInvalido
    {
        get
        {
            var nombres = Enum.GetNames<Moneda>();
            var opciones = nombres.Length == 1
                ? nombres[0]
                : $"{string.Join(", ", nombres[..^1])} o {nombres[^1]}";
            return $"La moneda debe ser {opciones}.";
        }
    }

    public static Moneda Parsear(string? texto)
    {
        var limpio = texto?.Trim() ?? string.Empty;

        if (limpio.Length == 0
            || !limpio.All(char.IsAsciiLetter)
            || !Enum.TryParse<Moneda>(limpio, ignoreCase: false, out var moneda)
            || !Enum.IsDefined(moneda))
        {
            throw new DominioException(MensajeInvalido);
        }

        return moneda;
    }
}
