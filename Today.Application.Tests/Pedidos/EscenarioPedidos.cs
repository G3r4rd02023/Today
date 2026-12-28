using Today.Application.Tests.Fakes;
using Today.Domain.Pedidos;
using Today.Domain.Tiendas;

namespace Today.Application.Tests.Pedidos;

internal sealed class EscenarioPedidos
{
    public static readonly Guid UsuarioA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    public static readonly Guid UsuarioB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    // Usuario sin tienda configurada.
    public static readonly Guid UsuarioC = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");

    public static readonly DateTimeOffset Ahora = new(2026, 12, 28, 12, 0, 0, TimeSpan.Zero);

    public FakeTiendaRepository Tiendas { get; } = new();

    public FakePedidoRepository Pedidos { get; } = new();

    public FakeUnitOfWork UnitOfWork { get; } = new();

    public FakeReloj Reloj { get; } = new() { Ahora = Ahora };

    public Tienda TiendaA { get; }

    public Tienda TiendaB { get; }

    public EscenarioPedidos(bool conTiendaB = true)
    {
        TiendaA = Tienda.Crear(UsuarioA, "Boutique Luna", Moneda.MXN, "+52 55 1234 5678", "Ropa");
        Tiendas.Tiendas.Add(TiendaA);

        if (conTiendaB)
        {
            TiendaB = Tienda.Crear(UsuarioB, "Tienda B", Moneda.USD, "+1 555 123 4567", null);
            Tiendas.Tiendas.Add(TiendaB);
        }
        else
        {
            TiendaB = null!;
        }
    }

    public Pedido AgregarPedido(
        Tienda tienda,
        string cliente = "María López",
        string telefono = "+52 55 1234 5678",
        decimal monto = 250.50m,
        EstadoPedido estado = EstadoPedido.Pendiente,
        DateOnly? fechaEntrega = null,
        string? notas = "Entregar por la tarde",
        OrigenPedido origen = OrigenPedido.Manual,
        DateTimeOffset? creadoEn = null)
    {
        var pedido = Pedido.Crear(
            tienda.Id,
            cliente,
            telefono,
            monto,
            estado,
            fechaEntrega ?? new DateOnly(2026, 12, 30),
            notas,
            origen,
            creadoEn ?? Ahora);

        Pedidos.Pedidos.Add(pedido);
        return pedido;
    }
}
