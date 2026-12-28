using Today.Domain.Excepciones;

namespace Today.Domain.Usuarios;

public class Usuario
{
    public const int LongitudMinimaNombre = 2;
    public const int LongitudMaximaNombre = 80;

    public Guid Id { get; private set; }
    public string Nombre { get; private set; } = string.Empty;
    public Email Email { get; private set; } = null!;
    public string PasswordHash { get; private set; } = string.Empty;
    public DateTimeOffset FechaCreacion { get; private set; }

    private Usuario()
    {
    }

    public static Usuario Crear(string? nombre, string? email, string passwordHash, DateTimeOffset fechaCreacion)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new DominioException("El hash de la contraseña es obligatorio.");
        }

        return new Usuario
        {
            Id = Guid.NewGuid(),
            Nombre = ValidarNombre(nombre),
            Email = Email.Crear(email),
            PasswordHash = passwordHash,
            FechaCreacion = fechaCreacion,
        };
    }

    public void CambiarContrasena(string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new DominioException("El hash de la contraseña es obligatorio.");
        }

        PasswordHash = passwordHash;
    }

    private static string ValidarNombre(string? nombre)
    {
        var limpio = nombre?.Trim() ?? string.Empty;

        if (limpio.Length < LongitudMinimaNombre || limpio.Length > LongitudMaximaNombre)
        {
            throw new DominioException(
                $"El nombre debe tener entre {LongitudMinimaNombre} y {LongitudMaximaNombre} caracteres.");
        }

        return limpio;
    }
}
