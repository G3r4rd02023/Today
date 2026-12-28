using Today.Application.Excepciones;
using Today.Application.Tests.Fakes;
using Today.Application.Tiendas.ObtenerTienda;
using Today.Domain.Tiendas;

namespace Today.Application.Tests.Tiendas;

public class ObtenerTiendaCasoDeUsoTests
{
    private static readonly Guid UsuarioA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid UsuarioB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    private readonly FakeTiendaRepository _tiendas = new();
    private readonly ObtenerTiendaCasoDeUso _casoDeUso;
    private readonly Tienda _tiendaA;

    public ObtenerTiendaCasoDeUsoTests()
    {
        _casoDeUso = new ObtenerTiendaCasoDeUso(_tiendas);

        _tiendaA = Tienda.Crear(UsuarioA, "Boutique Luna", Moneda.MXN, "+52 55 1234 5678", "Ropa");
        _tiendas.Tiendas.Add(_tiendaA);
    }

    [Fact]
    public async Task Devuelve_la_tienda_del_usuario()
    {
        var respuesta = await _casoDeUso.EjecutarAsync(UsuarioA, default);

        Assert.Equal(_tiendaA.Id, respuesta.Id);
        Assert.Equal("Boutique Luna", respuesta.Nombre);
        Assert.Equal("MXN", respuesta.Moneda);
        Assert.Equal("525512345678", respuesta.TelefonoWhatsapp);
        Assert.Equal("Ropa", respuesta.Rubro);
    }

    [Fact]
    public async Task Lanza_NoEncontrado_si_el_usuario_no_tiene_tienda()
    {
        var excepcion = await Assert.ThrowsAsync<NoEncontradoException>(() =>
            _casoDeUso.EjecutarAsync(UsuarioB, default));

        Assert.Equal("Todavía no tienes una tienda configurada.", excepcion.Message);
    }

    [Fact]
    public async Task No_devuelve_la_tienda_de_otro_usuario()
    {
        var tiendaB = Tienda.Crear(UsuarioB, "Tienda B", Moneda.USD, "+1 555 123 4567", null);
        _tiendas.Tiendas.Add(tiendaB);

        var respuesta = await _casoDeUso.EjecutarAsync(UsuarioB, default);

        Assert.Equal(tiendaB.Id, respuesta.Id);
        Assert.Equal("Tienda B", respuesta.Nombre);
    }
}
