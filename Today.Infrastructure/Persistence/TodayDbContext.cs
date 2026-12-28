using Microsoft.EntityFrameworkCore;
using Today.Domain.Tiendas;
using Today.Domain.Usuarios;

namespace Today.Infrastructure.Persistence;

public class TodayDbContext(DbContextOptions<TodayDbContext> options) : DbContext(options)
{
    public DbSet<Usuario> Usuarios => Set<Usuario>();

    public DbSet<TokenRecuperacion> TokensRecuperacion => Set<TokenRecuperacion>();

    public DbSet<Tienda> Tiendas => Set<Tienda>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TodayDbContext).Assembly);
    }
}
