namespace Today.Application.Abstracciones;

public interface IReloj
{
    DateTimeOffset Ahora { get; }

    DateOnly ObtenerFechaLocal(string zonaHorariaId);
}
