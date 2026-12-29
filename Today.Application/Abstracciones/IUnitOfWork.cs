namespace Today.Application.Abstracciones;

public interface IUnitOfWork
{
    Task GuardarCambiosAsync(CancellationToken ct);

    Task EjecutarEnTransaccionAsync(
        Func<CancellationToken, Task> operacion,
        CancellationToken ct);
}
