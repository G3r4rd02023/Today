using System.Security.Cryptography;
using System.Text;
using Today.Application.Abstracciones;

namespace Today.Infrastructure.Seguridad;

public sealed class GeneradorTokenRecuperacion : IGeneradorTokenRecuperacion
{
    private const int BytesAleatorios = 32;

    public string Generar()
    {
        var bytes = RandomNumberGenerator.GetBytes(BytesAleatorios);
        return Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    public string CalcularHash(string token)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
