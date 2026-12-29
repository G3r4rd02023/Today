using Today.Application.Abstracciones;
using Today.Domain.Usuarios;

namespace Today.Application.Tests.Fakes;

public sealed class FakeUsuarioRepository : IUsuarioRepository
{
    public List<Usuario> Usuarios { get; } = [];

    public Task<Usuario?> ObtenerPorIdAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(Usuarios.FirstOrDefault(u => u.Id == id));

    public Task<Usuario?> ObtenerPorEmailAsync(string email, CancellationToken ct) =>
        Task.FromResult(Usuarios.FirstOrDefault(u => u.Email.Valor == email));

    public Task<bool> ExisteEmailAsync(string email, CancellationToken ct) =>
        Task.FromResult(Usuarios.Any(u => u.Email.Valor == email));

    public Task AgregarAsync(Usuario usuario, CancellationToken ct)
    {
        Usuarios.Add(usuario);
        return Task.CompletedTask;
    }
}

public sealed class FakeTokenRecuperacionRepository : ITokenRecuperacionRepository
{
    public List<TokenRecuperacion> Tokens { get; } = [];

    public Task<TokenRecuperacion?> ObtenerPorHashAsync(string tokenHash, CancellationToken ct) =>
        Task.FromResult(Tokens.FirstOrDefault(t => t.TokenHash == tokenHash));

    public Task AgregarAsync(TokenRecuperacion token, CancellationToken ct)
    {
        Tokens.Add(token);
        return Task.CompletedTask;
    }
}

public sealed class FakeUnitOfWork : IUnitOfWork
{
    public int GuardadoCount { get; private set; }
    public int TransaccionCount { get; private set; }

    public Task GuardarCambiosAsync(CancellationToken ct)
    {
        GuardadoCount++;
        return Task.CompletedTask;
    }

    public Task EjecutarEnTransaccionAsync(
        Func<CancellationToken, Task> operacion,
        CancellationToken ct)
    {
        TransaccionCount++;
        return operacion(ct);
    }
}

public sealed class FakeReloj : IReloj
{
    public DateTimeOffset Ahora { get; set; } = new(2026, 12, 28, 12, 0, 0, TimeSpan.Zero);

    public DateOnly ObtenerFechaLocal(string zonaHorariaId)
    {
        var zona = TimeZoneInfo.FindSystemTimeZoneById(zonaHorariaId);
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(Ahora, zona).DateTime);
    }
}

// Hash reversible solo para pruebas: nunca contiene el texto plano.
public sealed class FakeHasher : IHasher
{
    public string Hashear(string texto) => "HASH(" + new string(texto.Reverse().ToArray()) + ")";

    public bool Verificar(string texto, string hash) => Hashear(texto) == hash;
}

public sealed class FakeGeneradorTokenRecuperacion : IGeneradorTokenRecuperacion
{
    public const string TokenPlano = "token-recuperacion-de-prueba";

    public string Generar() => TokenPlano;

    public string CalcularHash(string token) => "SHA(" + token + ")";
}

public sealed class FakeGeneradorTokenAcceso(FakeReloj reloj) : IGeneradorTokenAcceso
{
    public TokenAcceso Generar(Usuario usuario) =>
        new($"jwt-de-prueba-{usuario.Id}", reloj.Ahora.AddDays(7));
}

public sealed class FakeEmailSender : IEmailSender
{
    public List<(string Destinatario, string Nombre, string Token)> Envios { get; } = [];

    public Task EnviarRecuperacionContrasenaAsync(string destinatario, string nombre, string token, CancellationToken ct)
    {
        Envios.Add((destinatario, nombre, token));
        return Task.CompletedTask;
    }
}
