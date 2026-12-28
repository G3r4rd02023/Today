using Microsoft.Extensions.DependencyInjection;
using Today.Application.Abstracciones;
using Today.Domain.Pedidos;
using Today.Domain.Tiendas;
using Today.Domain.Usuarios;
using Today.Infrastructure.Persistence;

namespace Today.API.Tests;

public class TiendaRepositoryTests
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 28, 8, 0, 0, TimeSpan.Zero);

    private static async Task<Tienda> SembrarTiendaAsync(ApiFactory factory, string email, string nombre)
    {
        using var scope = factory.Services.CreateScope();
        var contexto = scope.ServiceProvider.GetRequiredService<TodayDbContext>();

        var usuario = Usuario.Crear("Ana Pérez", email, "HASH", Ahora);
        contexto.Usuarios.Add(usuario);

        var tienda = Tienda.Crear(usuario.Id, nombre, Moneda.MXN, "+52 55 1234 5678", null);
        contexto.Tiendas.Add(tienda);

        await contexto.SaveChangesAsync();
        return tienda;
    }

    private static async Task AgregarPedidoAsync(ApiFactory factory, Guid tiendaId, bool eliminado = false)
    {
        using var scope = factory.Services.CreateScope();
        var contexto = scope.ServiceProvider.GetRequiredService<TodayDbContext>();

        var pedido = Pedido.Crear(
            tiendaId,
            "María López",
            "+52 55 1234 5678",
            250.50m,
            EstadoPedido.Pendiente,
            new DateOnly(2026, 12, 30),
            null,
            OrigenPedido.Manual,
            Ahora);

        if (eliminado)
        {
            pedido.Eliminar(Ahora.AddHours(1));
        }

        contexto.Pedidos.Add(pedido);
        await contexto.SaveChangesAsync();
    }

    [Fact]
    public async Task TienePedidos_devuelve_false_si_la_tienda_no_tiene_pedidos()
    {
        using var factory = new ApiFactory();
        var tienda = await SembrarTiendaAsync(factory, "ana@ejemplo.com", "Tienda A");

        using var scope = factory.Services.CreateScope();
        var tiendas = scope.ServiceProvider.GetRequiredService<ITiendaRepository>();

        Assert.False(await tiendas.TienePedidosAsync(tienda.Id, default));
        Assert.False(await tiendas.TienePedidosAsync(Guid.NewGuid(), default));
    }

    [Fact]
    public async Task TienePedidos_solo_cuenta_los_pedidos_de_la_tienda()
    {
        using var factory = new ApiFactory();
        var tiendaA = await SembrarTiendaAsync(factory, "a@ejemplo.com", "Tienda A");
        var tiendaB = await SembrarTiendaAsync(factory, "b@ejemplo.com", "Tienda B");
        await AgregarPedidoAsync(factory, tiendaB.Id);

        using var scope = factory.Services.CreateScope();
        var tiendas = scope.ServiceProvider.GetRequiredService<ITiendaRepository>();

        Assert.False(await tiendas.TienePedidosAsync(tiendaA.Id, default));
        Assert.True(await tiendas.TienePedidosAsync(tiendaB.Id, default));
    }

    [Fact]
    public async Task TienePedidos_cuenta_tambien_los_pedidos_eliminados()
    {
        using var factory = new ApiFactory();
        var tienda = await SembrarTiendaAsync(factory, "ana@ejemplo.com", "Tienda A");
        await AgregarPedidoAsync(factory, tienda.Id, eliminado: true);

        using var scope = factory.Services.CreateScope();
        var tiendas = scope.ServiceProvider.GetRequiredService<ITiendaRepository>();

        Assert.True(await tiendas.TienePedidosAsync(tienda.Id, default));
    }
}
