using Today.Domain.Excepciones;

namespace Today.Domain.Usuarios;

public class TokenRecuperacion
{
    public static readonly TimeSpan Vigencia = TimeSpan.FromMinutes(60);

    public Guid Id { get; private set; }
    public Guid UsuarioId { get; private set; }
    public string TokenHash { get; private set; } = string.Empty;
    public DateTimeOffset Expira { get; private set; }
    public DateTimeOffset? UsadoEn { get; private set; }

    private TokenRecuperacion()
    {
    }

    public static TokenRecuperacion Crear(Guid usuarioId, string tokenHash, DateTimeOffset ahora)
    {
        if (string.IsNullOrWhiteSpace(tokenHash))
        {
            throw new DominioException("El hash del token es obligatorio.");
        }

        return new TokenRecuperacion
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            TokenHash = tokenHash,
            Expira = ahora.Add(Vigencia),
        };
    }

    public bool EstaVigente(DateTimeOffset ahora) => UsadoEn is null && ahora < Expira;

    public void Consumir(DateTimeOffset ahora)
    {
        if (!EstaVigente(ahora))
        {
            throw new DominioException("El enlace de recuperación no es válido o ha caducado.");
        }

        UsadoEn = ahora;
    }
}
