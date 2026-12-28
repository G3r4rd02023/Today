using System.Text.RegularExpressions;
using Today.Domain.Excepciones;

namespace Today.Domain.Compartidos;

/// <summary>
/// Teléfono en formato internacional: sólo dígitos con código de país.
/// Acepta separadores comunes (+, espacios, paréntesis, puntos y guiones) que se quitan
/// al guardar. Cualquier otro carácter, como letras, invalida el teléfono.
/// </summary>
public sealed partial record Telefono
{
    private const int LongitudMinima = 8;
    private const int LongitudMaxima = 15;

    public string Valor { get; }

    private Telefono(string valor)
    {
        Valor = valor;
    }

    public static Telefono Crear(string? texto)
    {
        if (!TryCrear(texto, out var telefono))
        {
            throw new DominioException(
                "El teléfono debe incluir el código de país y tener entre 8 y 15 dígitos.");
        }

        return telefono!;
    }

    public static bool TryCrear(string? texto, out Telefono? telefono)
    {
        telefono = null;

        if (string.IsNullOrWhiteSpace(texto))
        {
            return false;
        }

        var limpio = Separadores().Replace(texto.Trim(), string.Empty);

        if (limpio.Length is < LongitudMinima or > LongitudMaxima || !limpio.All(char.IsAsciiDigit))
        {
            return false;
        }

        telefono = new Telefono(limpio);
        return true;
    }

    public override string ToString() => Valor;

    [GeneratedRegex(@"[\s()+.\-]", RegexOptions.CultureInvariant)]
    private static partial Regex Separadores();
}
