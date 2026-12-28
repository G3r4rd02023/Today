using Microsoft.EntityFrameworkCore;
using Today.Domain.Usuarios;

namespace Today.Infrastructure.Persistence;

public class TodayDbContext(DbContextOptions<TodayDbContext> options) : DbContext(options)
{
    public DbSet<Usuario> Usuarios => Set<Usuario>();

    public DbSet<TokenRecuperacion> TokensRecuperacion => Set<TokenRecuperacion>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TodayDbContext).Assembly);
    }
}
