using Today.Application.Abstracciones;

namespace Today.Infrastructure;

public sealed class SistemaReloj : IReloj
{
    public DateTimeOffset Ahora => DateTimeOffset.UtcNow;

    public DateOnly ObtenerFechaLocal(string zonaHorariaId)
    {
        var zona = TimeZoneInfo.FindSystemTimeZoneById(zonaHorariaId);
        var ahoraLocal = TimeZoneInfo.ConvertTime(Ahora, zona);
        return DateOnly.FromDateTime(ahoraLocal.DateTime);
    }
}
