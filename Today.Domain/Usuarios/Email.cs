using System.Text.RegularExpressions;
using Today.Domain.Excepciones;

namespace Today.Domain.Usuarios;

public sealed partial record Email
{
    private const int LongitudMaxima = 254;
    private const int LongitudMaximaParteLocal = 64;

    public string Valor { get; }

    private Email(string valor)
    {
        Valor = valor;
    }

    public static Email Crear(string? texto)
    {
        if (!TryCrear(texto, out var email))
        {
            throw new DominioException("El correo electrónico no es válido.");
        }

        return email!;
    }

    public static bool TryCrear(string? texto, out Email? email)
    {
        email = null;

        if (string.IsNullOrWhiteSpace(texto))
        {
            return false;
        }

        var normalizado = texto.Trim().ToLowerInvariant();

        if (normalizado.Length > LongitudMaxima || !FormatoEmail().IsMatch(normalizado))
        {
            return false;
        }

        if (normalizado.Split('@')[0].Length > LongitudMaximaParteLocal)
        {
            return false;
        }

        email = new Email(normalizado);
        return true;
    }

    public override string ToString() => Valor;

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.CultureInvariant)]
    private static partial Regex FormatoEmail();
}
