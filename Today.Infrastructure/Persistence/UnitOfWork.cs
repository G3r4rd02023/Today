using Today.Application.Abstracciones;

namespace Today.Infrastructure.Persistence;

public sealed class UnitOfWork(TodayDbContext contexto) : IUnitOfWork
{
    public Task GuardarCambiosAsync(CancellationToken ct) => contexto.SaveChangesAsync(ct);

    public async Task EjecutarEnTransaccionAsync(
        Func<CancellationToken, Task> operacion,
        CancellationToken ct)
    {
        await using var transaccion = await contexto.Database.BeginTransactionAsync(ct);

        try
        {
            await operacion(ct);
            await transaccion.CommitAsync(ct);
        }
        catch
        {
            await transaccion.RollbackAsync(CancellationToken.None);
            throw;
        }
    }
}
