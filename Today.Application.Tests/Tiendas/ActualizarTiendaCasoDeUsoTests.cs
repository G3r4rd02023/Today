using Today.Application.Excepciones;
using Today.Application.Tests.Fakes;
using Today.Application.Tiendas.ActualizarTienda;
using Today.Domain.Excepciones;
using Today.Domain.Tiendas;

namespace Today.Application.Tests.Tiendas;

public class ActualizarTiendaCasoDeUsoTests
{
    private static readonly Guid UsuarioA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid UsuarioB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    private readonly FakeTiendaRepository _tiendas = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly ActualizarTiendaCasoDeUso _casoDeUso;
    private readonly Tienda _tiendaA;

    public ActualizarTiendaCasoDeUsoTests()
    {
        _casoDeUso = new ActualizarTiendaCasoDeUso(_tiendas, _unitOfWork);

        _tiendaA = Tienda.Crear(UsuarioA, "Boutique Luna", Moneda.MXN, "+52 55 1234 5678", "Ropa");
        _tiendas.Tiendas.Add(_tiendaA);
    }

    private static ActualizarTiendaSolicitud SolicitudValida(
        string nombre = "Boutique Luna",
        string moneda = "MXN",
        string telefonoWhatsapp = "+52 55 1234 5678",
        string? rubro = "Ropa") =>
        new(nombre, moneda, telefonoWhatsapp, rubro);

    private void AssertTiendaOriginalIntacta()
    {
        Assert.Equal("Boutique Luna", _tiendaA.Nombre);
        Assert.Equal(Moneda.MXN, _tiendaA.Moneda);
        Assert.Equal("525512345678", _tiendaA.TelefonoWhatsapp.Valor);
        Assert.Equal("Ropa", _tiendaA.Rubro);
    }

    [Fact]
    public async Task Actualiza_los_datos_de_la_tienda()
    {
        var respuesta = await _casoDeUso.EjecutarAsync(
            UsuarioA,
            new ActualizarTiendaSolicitud("  Luna Nueva  ", "USD", "+1 (555) 123-4567", "  Moda  "),
            default);

        Assert.Equal(_tiendaA.Id, respuesta.Id);
        Assert.Equal("Luna Nueva", respuesta.Nombre);
        Assert.Equal("USD", respuesta.Moneda);
        Assert.Equal("15551234567", respuesta.TelefonoWhatsapp);
        Assert.Equal("Moda", respuesta.Rubro);
        Assert.Equal("Luna Nueva", _tiendaA.Nombre);
        Assert.Equal(Moneda.USD, _tiendaA.Moneda);
        Assert.Equal(1, _unitOfWork.GuardadoCount);
    }

    [Fact]
    public async Task Permite_quitar_el_rubro()
    {
        var respuesta = await _casoDeUso.EjecutarAsync(
            UsuarioA,
            SolicitudValida(rubro: "   "),
            default);

        Assert.Null(respuesta.Rubro);
        Assert.Null(_tiendaA.Rubro);
        Assert.Equal(1, _unitOfWork.GuardadoCount);
    }

    [Fact]
    public async Task Sin_pedidos_permite_cambiar_la_moneda()
    {
        var respuesta = await _casoDeUso.EjecutarAsync(UsuarioA, SolicitudValida(moneda: "L"), default);

        Assert.Equal("L", respuesta.Moneda);
        Assert.Equal(Moneda.L, _tiendaA.Moneda);
        Assert.Equal(1, _unitOfWork.GuardadoCount);
    }

    [Fact]
    public async Task Con_pedidos_no_permite_cambiar_la_moneda()
    {
        _tiendas.TiendasConPedidos.Add(_tiendaA.Id);

        var excepcion = await Assert.ThrowsAsync<ConflictoException>(() =>
            _casoDeUso.EjecutarAsync(
                UsuarioA,
                new ActualizarTiendaSolicitud("Luna Nueva", "USD", "+1 (555) 123-4567", "Moda"),
                default));

        Assert.Equal("No puedes cambiar la moneda porque la tienda ya tiene pedidos.", excepcion.Message);
        AssertTiendaOriginalIntacta();
        Assert.Equal(0, _unitOfWork.GuardadoCount);
    }

    [Fact]
    public async Task Con_pedidos_permite_editar_si_la_moneda_no_cambia()
    {
        _tiendas.TiendasConPedidos.Add(_tiendaA.Id);

        var respuesta = await _casoDeUso.EjecutarAsync(
            UsuarioA,
            new ActualizarTiendaSolicitud("Luna Nueva", "MXN", "+1 (555) 123-4567", "Moda"),
            default);

        Assert.Equal("Luna Nueva", respuesta.Nombre);
        Assert.Equal("MXN", respuesta.Moneda);
        Assert.Equal("15551234567", respuesta.TelefonoWhatsapp);
        Assert.Equal("Moda", respuesta.Rubro);
        Assert.Equal(1, _unitOfWork.GuardadoCount);
    }

    [Fact]
    public async Task No_actualiza_si_el_usuario_no_tiene_tienda()
    {
        var excepcion = await Assert.ThrowsAsync<NoEncontradoException>(() =>
            _casoDeUso.EjecutarAsync(UsuarioB, SolicitudValida(nombre: "Tienda B"), default));

        Assert.Equal("Todavía no tienes una tienda configurada.", excepcion.Message);
        AssertTiendaOriginalIntacta();
        Assert.Equal(0, _unitOfWork.GuardadoCount);
    }

    [Fact]
    public async Task Cada_usuario_actualiza_solo_su_propia_tienda()
    {
        var tiendaB = Tienda.Crear(UsuarioB, "Tienda B", Moneda.USD, "+1 555 123 4567", null);
        _tiendas.Tiendas.Add(tiendaB);

        await _casoDeUso.EjecutarAsync(
            UsuarioB,
            new ActualizarTiendaSolicitud("Tienda B Nueva", "USD", "+1 555 000 1111", null),
            default);

        Assert.Equal("Tienda B Nueva", tiendaB.Nombre);
        Assert.Equal("15550001111", tiendaB.TelefonoWhatsapp.Valor);
        AssertTiendaOriginalIntacta();
        Assert.Equal(1, _unitOfWork.GuardadoCount);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("mxn")]
    [InlineData("EUR")]
    [InlineData("1")]
    [InlineData("MXN, USD")]
    public async Task Rechaza_una_moneda_invalida_sin_modificar_ni_guardar(string moneda)
    {
        var excepcion = await Assert.ThrowsAsync<DominioException>(() =>
            _casoDeUso.EjecutarAsync(UsuarioA, SolicitudValida(nombre: "Luna Nueva", moneda: moneda, telefonoWhatsapp: "+1 555 123 4567", rubro: "Moda"), default));

        Assert.Equal("La moneda debe ser L, MXN o USD.", excepcion.Message);
        AssertTiendaOriginalIntacta();
        Assert.Equal(0, _unitOfWork.GuardadoCount);
    }

    [Theory]
    [InlineData("A", "+1 555 123 4567", null)]
    [InlineData("Luna Nueva", "abc12345", null)]
    [InlineData("Luna Nueva", "1234567", null)]
    public async Task Rechaza_datos_invalidos_sin_modificar_ni_guardar(string nombre, string telefono, string? rubro)
    {
        await Assert.ThrowsAsync<DominioException>(() =>
            _casoDeUso.EjecutarAsync(UsuarioA, SolicitudValida(nombre: nombre, telefonoWhatsapp: telefono, rubro: rubro), default));

        AssertTiendaOriginalIntacta();
        Assert.Equal(0, _unitOfWork.GuardadoCount);
    }

    [Fact]
    public async Task Rechaza_un_rubro_de_mas_de_80_caracteres_sin_modificar_ni_guardar()
    {
        await Assert.ThrowsAsync<DominioException>(() =>
            _casoDeUso.EjecutarAsync(UsuarioA, SolicitudValida(nombre: "Luna Nueva", telefonoWhatsapp: "+1 555 123 4567", rubro: new string('r', 81)), default));

        AssertTiendaOriginalIntacta();
        Assert.Equal(0, _unitOfWork.GuardadoCount);
    }
}
