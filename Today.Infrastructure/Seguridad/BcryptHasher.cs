using Today.Application.Abstracciones;

namespace Today.Infrastructure.Seguridad;

public sealed class BcryptHasher : IHasher
{
    public string Hashear(string texto) => BCrypt.Net.BCrypt.EnhancedHashPassword(texto);

    public bool Verificar(string texto, string hash) => BCrypt.Net.BCrypt.EnhancedVerify(texto, hash);
}
