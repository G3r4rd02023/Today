namespace Today.Application.Abstracciones;

public interface IUnitOfWork
{
    Task GuardarCambiosAsync(CancellationToken ct);
}
