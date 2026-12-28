using Today.Application.Abstracciones;

namespace Today.Infrastructure;

public sealed class SistemaReloj : IReloj
{
    public DateTimeOffset Ahora => DateTimeOffset.UtcNow;
}
