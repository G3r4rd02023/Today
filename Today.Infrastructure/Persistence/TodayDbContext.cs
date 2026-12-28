using Microsoft.EntityFrameworkCore;
using Today.Domain.Pedidos;
using Today.Domain.Tiendas;
using Today.Domain.Usuarios;

namespace Today.Infrastructure.Persistence;

public class TodayDbContext(DbContextOptions<TodayDbContext> options) : DbContext(options)
{
    public DbSet<Usuario> Usuarios => Set<Usuario>();

    public DbSet<TokenRecuperacion> TokensRecuperacion => Set<TokenRecuperacion>();

    public DbSet<Tienda> Tiendas => Set<Tienda>();

    public DbSet<Pedido> Pedidos => Set<Pedido>();

    public DbSet<HistorialEstadoPedido> HistorialesEstadoPedido => Set<HistorialEstadoPedido>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TodayDbContext).Assembly);
    }
}
