using Today.Application.Abstracciones;

namespace Today.Infrastructure.Persistence;

public sealed class UnitOfWork(TodayDbContext contexto) : IUnitOfWork
{
    public Task GuardarCambiosAsync(CancellationToken ct) => contexto.SaveChangesAsync(ct);
}
