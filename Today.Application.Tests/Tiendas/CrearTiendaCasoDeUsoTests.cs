using Today.Application.Excepciones;
using Today.Application.Tests.Fakes;
using Today.Application.Tiendas.CrearTienda;
using Today.Domain.Excepciones;
using Today.Domain.Tiendas;

namespace Today.Application.Tests.Tiendas;

public class CrearTiendaCasoDeUsoTests
{
    private static readonly Guid UsuarioA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid UsuarioB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    private readonly FakeTiendaRepository _tiendas = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly CrearTiendaCasoDeUso _casoDeUso;

    public CrearTiendaCasoDeUsoTests()
    {
        _casoDeUso = new CrearTiendaCasoDeUso(_tiendas, _unitOfWork);
    }

    private static CrearTiendaSolicitud SolicitudValida(
        string nombre = "Boutique Luna",
        string moneda = "MXN",
        string telefonoWhatsapp = "+52 55 1234 5678",
        string? rubro = "Ropa") =>
        new(nombre, moneda, telefonoWhatsapp, rubro);

    [Fact]
    public async Task Crea_la_tienda_del_usuario_y_guarda_los_datos_normalizados()
    {
        var respuesta = await _casoDeUso.EjecutarAsync(
            UsuarioA,
            new CrearTiendaSolicitud("  Boutique Luna  ", "MXN", "+52 (55) 1234-5678", "  Ropa  "),
            default);

        Assert.NotEqual(Guid.Empty, respuesta.Id);
        Assert.Equal("Boutique Luna", respuesta.Nombre);
        Assert.Equal("MXN", respuesta.Moneda);
        Assert.Equal("525512345678", respuesta.TelefonoWhatsapp);
        Assert.Equal("Ropa", respuesta.Rubro);

        var tienda = Assert.Single(_tiendas.Tiendas);
        Assert.Equal(respuesta.Id, tienda.Id);
        Assert.Equal(UsuarioA, tienda.UsuarioId);
        Assert.Equal(1, _unitOfWork.GuardadoCount);
    }

    [Theory]
    [InlineData("L")]
    [InlineData("MXN")]
    [InlineData("USD")]
    public async Task Acepta_las_monedas_de_la_lista(string moneda)
    {
        var respuesta = await _casoDeUso.EjecutarAsync(UsuarioA, SolicitudValida(moneda: moneda), default);

        Assert.Equal(moneda, respuesta.Moneda);
        Assert.Equal(moneda, Assert.Single(_tiendas.Tiendas).Moneda.ToString());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("mxn")]
    [InlineData("Usd")]
    [InlineData("EUR")]
    [InlineData("1")]
    [InlineData("0")]
    [InlineData("2")]
    [InlineData("MXN, USD")]
    [InlineData("MXN,USD")]
    [InlineData("L MXN")]
    public async Task Rechaza_una_moneda_invalida_sin_guardar(string moneda)
    {
        var excepcion = await Assert.ThrowsAsync<DominioException>(() =>
            _casoDeUso.EjecutarAsync(UsuarioA, SolicitudValida(moneda: moneda), default));

        Assert.Equal("La moneda debe ser L, MXN o USD.", excepcion.Message);
        Assert.Empty(_tiendas.Tiendas);
        Assert.Equal(0, _unitOfWork.GuardadoCount);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("A")]
    public async Task Rechaza_un_nombre_invalido_sin_guardar(string? nombre)
    {
        await Assert.ThrowsAsync<DominioException>(() =>
            _casoDeUso.EjecutarAsync(UsuarioA, SolicitudValida(nombre: nombre!), default));

        Assert.Empty(_tiendas.Tiendas);
        Assert.Equal(0, _unitOfWork.GuardadoCount);
    }

    [Fact]
    public async Task Rechaza_un_nombre_de_mas_de_80_caracteres()
    {
        await Assert.ThrowsAsync<DominioException>(() =>
            _casoDeUso.EjecutarAsync(UsuarioA, SolicitudValida(nombre: new string('a', 81)), default));

        Assert.Empty(_tiendas.Tiendas);
        Assert.Equal(0, _unitOfWork.GuardadoCount);
    }

    [Theory]
    [InlineData("")]
    [InlineData("1234567")]
    [InlineData("abc12345")]
    [InlineData("5255#1234")]
    public async Task Rechaza_un_telefono_invalido_sin_guardar(string telefono)
    {
        await Assert.ThrowsAsync<DominioException>(() =>
            _casoDeUso.EjecutarAsync(UsuarioA, SolicitudValida(telefonoWhatsapp: telefono), default));

        Assert.Empty(_tiendas.Tiendas);
        Assert.Equal(0, _unitOfWork.GuardadoCount);
    }

    [Fact]
    public async Task Rechaza_un_rubro_de_mas_de_80_caracteres()
    {
        await Assert.ThrowsAsync<DominioException>(() =>
            _casoDeUso.EjecutarAsync(UsuarioA, SolicitudValida(rubro: new string('r', 81)), default));

        Assert.Empty(_tiendas.Tiendas);
        Assert.Equal(0, _unitOfWork.GuardadoCount);
    }

    [Fact]
    public async Task No_permite_una_segunda_tienda_para_el_mismo_usuario()
    {
        await _casoDeUso.EjecutarAsync(UsuarioA, SolicitudValida(), default);

        var excepcion = await Assert.ThrowsAsync<ConflictoException>(() =>
            _casoDeUso.EjecutarAsync(UsuarioA, SolicitudValida(nombre: "Otra tienda"), default));

        Assert.Equal("Ya tienes una tienda configurada.", excepcion.Message);
        var tienda = Assert.Single(_tiendas.Tiendas);
        Assert.Equal("Boutique Luna", tienda.Nombre);
        Assert.Equal(1, _unitOfWork.GuardadoCount);
    }

    [Fact]
    public async Task Cada_usuario_puede_crear_su_propia_tienda()
    {
        await _casoDeUso.EjecutarAsync(UsuarioA, SolicitudValida(nombre: "Tienda A"), default);
        await _casoDeUso.EjecutarAsync(UsuarioB, SolicitudValida(nombre: "Tienda B"), default);

        Assert.Equal(2, _tiendas.Tiendas.Count);
        Assert.Contains(_tiendas.Tiendas, t => t.UsuarioId == UsuarioA && t.Nombre == "Tienda A");
        Assert.Contains(_tiendas.Tiendas, t => t.UsuarioId == UsuarioB && t.Nombre == "Tienda B");
        Assert.Equal(2, _unitOfWork.GuardadoCount);
    }
}
