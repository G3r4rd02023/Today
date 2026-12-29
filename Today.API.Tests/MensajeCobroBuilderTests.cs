using Today.Application.Abstracciones;
using Today.Domain.Pedidos;
using Today.Domain.Tiendas;
using Today.Infrastructure.Mensajes;

namespace Today.API.Tests;

public class MensajeCobroBuilderTests
{
    private static readonly Guid UsuarioId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

    [Fact]
    public void Construir_rellena_la_plantilla_con_monto_y_fecha_en_espanol()
    {
        var tienda = Tienda.Crear(
            UsuarioId,
            "La Tienda de José",
            Moneda.MXN,
            "+52 55 1234 5678",
            null);
        var pedido = Pedido.Crear(
            tienda.Id,
            "María Núñez",
            "+52 55 1234 5678",
            1234.5m,
            EstadoPedido.Pendiente,
            new DateOnly(2026, 12, 30),
            null,
            OrigenPedido.Manual,
            new DateTimeOffset(2026, 12, 28, 12, 0, 0, TimeSpan.Zero));
        IMensajeCobroBuilder builder = new MensajeCobroBuilder();

        var mensaje = builder.Construir(pedido, tienda);

        Assert.Equal(
            "Hola María Núñez, te escribo de La Tienda de José para recordarte tu pedido por un monto de MXN 1,234.50, con entrega programada para el 30 de diciembre de 2026. ¡Gracias!",
            mensaje);
    }

    [Fact]
    public void ConstruirCodificadoParaUrl_se_puede_decodificar_sin_perder_acentos_ni_signos()
    {
        var tienda = Tienda.Crear(
            UsuarioId,
            "La Tienda de José",
            Moneda.MXN,
            "+52 55 1234 5678",
            null);
        var pedido = Pedido.Crear(
            tienda.Id,
            "María Núñez & compañía",
            "+52 55 1234 5678",
            99.99m,
            EstadoPedido.Pendiente,
            new DateOnly(2026, 1, 5),
            null,
            OrigenPedido.Manual,
            new DateTimeOffset(2026, 12, 28, 12, 0, 0, TimeSpan.Zero));
        var builder = new MensajeCobroBuilder();

        var mensaje = builder.Construir(pedido, tienda);
        var codificado = builder.ConstruirCodificadoParaUrl(pedido, tienda);

        Assert.DoesNotContain(" ", codificado);
        Assert.DoesNotContain("á", codificado);
        Assert.Equal(mensaje, Uri.UnescapeDataString(codificado));
    }
}
