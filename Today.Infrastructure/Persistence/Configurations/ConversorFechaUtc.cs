using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Today.Infrastructure.Persistence.Configurations;

/// <summary>
/// Guarda las marcas de tiempo como <c>datetime2</c> en UTC y las devuelve como
/// <see cref="DateTimeOffset"/> con offset cero. Así se conserva el instante y la base de datos
/// puede ordenar y comparar por fecha (SQLite no ordena por <see cref="DateTimeOffset"/>).
/// </summary>
internal static class ConversorFechaUtc
{
    public static readonly ValueConverter<DateTimeOffset, DateTime> Instancia = new(
        valor => valor.UtcDateTime,
        valor => new DateTimeOffset(DateTime.SpecifyKind(valor, DateTimeKind.Utc)));
}
