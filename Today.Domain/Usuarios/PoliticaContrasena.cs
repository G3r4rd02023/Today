using System.Text;
using Today.Domain.Excepciones;

namespace Today.Domain.Usuarios;

public static class PoliticaContrasena
{
    public const int LongitudMinima = 8;

    // BCrypt sólo usa los primeros 72 bytes de la contraseña.
    public const int LongitudMaximaBytes = 72;

    public static void Validar(string? contrasena)
    {
        if (string.IsNullOrEmpty(contrasena))
        {
            throw new DominioException("La contraseña es obligatoria.");
        }

        if (contrasena.Length < LongitudMinima)
        {
            throw new DominioException($"La contraseña debe tener al menos {LongitudMinima} caracteres.");
        }

        if (Encoding.UTF8.GetByteCount(contrasena) > LongitudMaximaBytes)
        {
            throw new DominioException($"La contraseña no puede superar {LongitudMaximaBytes} bytes.");
        }
    }
}
