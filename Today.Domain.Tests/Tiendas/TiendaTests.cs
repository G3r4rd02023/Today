using Today.Domain.Excepciones;
using Today.Domain.Tiendas;

namespace Today.Domain.Tests.Tiendas;

public class TiendaTests
{
    private static readonly Guid UsuarioId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private static Tienda CrearTiendaValida() =>
        Tienda.Crear(UsuarioId, "Boutique Luna", Moneda.MXN, "+52 55 1234 5678", "Ropa");

    [Fact]
    public void Crear_guarda_los_datos_normalizados()
    {
        var tienda = Tienda.Crear(UsuarioId, "  Boutique Luna  ", Moneda.USD, "+52 (55) 1234-5678", "  Ropa  ");

        Assert.NotEqual(Guid.Empty, tienda.Id);
        Assert.Equal(UsuarioId, tienda.UsuarioId);
        Assert.Equal("Boutique Luna", tienda.Nombre);
        Assert.Equal(Moneda.USD, tienda.Moneda);
        Assert.Equal("525512345678", tienda.TelefonoWhatsapp.Valor);
        Assert.Equal("Ropa", tienda.Rubro);
    }

    [Fact]
    public void Crear_acepta_el_nombre_en_el_limite_minimo()
    {
        var tienda = Tienda.Crear(UsuarioId, "AB", Moneda.L, "12345678", null);

        Assert.Equal("AB", tienda.Nombre);
    }

    [Fact]
    public void Crear_acepta_el_nombre_en_el_limite_maximo()
    {
        var nombre = new string('a', Tienda.LongitudMaximaNombre);

        var tienda = Tienda.Crear(UsuarioId, nombre, Moneda.L, "12345678", null);

        Assert.Equal(nombre, tienda.Nombre);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("A")]
    public void Rechaza_un_nombre_demasiado_corto(string? nombre)
    {
        var excepcion = Assert.Throws<DominioException>(() =>
            Tienda.Crear(UsuarioId, nombre, Moneda.MXN, "+52 55 1234 5678", null));

        Assert.Equal("El nombre de la tienda debe tener entre 2 y 80 caracteres.", excepcion.Message);
    }

    [Fact]
    public void Rechaza_un_nombre_demasiado_largo()
    {
        var nombre = new string('a', Tienda.LongitudMaximaNombre + 1);

        var excepcion = Assert.Throws<DominioException>(() =>
            Tienda.Crear(UsuarioId, nombre, Moneda.MXN, "+52 55 1234 5678", null));

        Assert.Equal("El nombre de la tienda debe tener entre 2 y 80 caracteres.", excepcion.Message);
    }

    [Fact]
    public void Rechaza_un_usuario_vacio()
    {
        var excepcion = Assert.Throws<DominioException>(() =>
            Tienda.Crear(Guid.Empty, "Boutique Luna", Moneda.MXN, "+52 55 1234 5678", null));

        Assert.Equal("La tienda debe pertenecer a un usuario.", excepcion.Message);
    }

    [Fact]
    public void Rechaza_una_moneda_fuera_de_la_lista()
    {
        var excepcion = Assert.Throws<DominioException>(() =>
            Tienda.Crear(UsuarioId, "Boutique Luna", (Moneda)99, "+52 55 1234 5678", null));

        Assert.Equal("La moneda no es válida.", excepcion.Message);
    }

    [Fact]
    public void Rechaza_un_telefono_invalido()
    {
        Assert.Throws<DominioException>(() =>
            Tienda.Crear(UsuarioId, "Boutique Luna", Moneda.MXN, "abc12345", null));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Crear_guarda_un_rubro_vacio_como_null(string? rubro)
    {
        var tienda = Tienda.Crear(UsuarioId, "Boutique Luna", Moneda.MXN, "+52 55 1234 5678", rubro);

        Assert.Null(tienda.Rubro);
    }

    [Fact]
    public void Acepta_un_rubro_en_el_limite_maximo()
    {
        var rubro = new string('r', Tienda.LongitudMaximaRubro);

        var tienda = Tienda.Crear(UsuarioId, "Boutique Luna", Moneda.MXN, "+52 55 1234 5678", rubro);

        Assert.Equal(rubro, tienda.Rubro);
    }

    [Fact]
    public void Rechaza_un_rubro_demasiado_largo()
    {
        var rubro = new string('r', Tienda.LongitudMaximaRubro + 1);

        var excepcion = Assert.Throws<DominioException>(() =>
            Tienda.Crear(UsuarioId, "Boutique Luna", Moneda.MXN, "+52 55 1234 5678", rubro));

        Assert.Equal("El rubro no puede superar 80 caracteres.", excepcion.Message);
    }

    [Fact]
    public void ActualizarDatos_actualiza_todos_los_campos()
    {
        var tienda = CrearTiendaValida();

        tienda.ActualizarDatos("  Luna Nueva  ", "+1 (555) 123-4567", "  Moda  ");

        Assert.Equal("Luna Nueva", tienda.Nombre);
        Assert.Equal("15551234567", tienda.TelefonoWhatsapp.Valor);
        Assert.Equal("Moda", tienda.Rubro);
    }

    [Fact]
    public void ActualizarDatos_permite_quitar_el_rubro()
    {
        var tienda = CrearTiendaValida();

        tienda.ActualizarDatos("Boutique Luna", "+52 55 1234 5678", "   ");

        Assert.Null(tienda.Rubro);
    }

    [Fact]
    public void ActualizarDatos_no_modifica_nada_si_un_campo_es_invalido()
    {
        var tienda = CrearTiendaValida();

        Assert.Throws<DominioException>(() =>
            tienda.ActualizarDatos("Luna Nueva", "abc12345", "Moda"));

        Assert.Equal("Boutique Luna", tienda.Nombre);
        Assert.Equal("525512345678", tienda.TelefonoWhatsapp.Valor);
        Assert.Equal("Ropa", tienda.Rubro);
    }

    [Fact]
    public void ActualizarDatos_no_modifica_nada_si_el_nombre_es_invalido()
    {
        var tienda = CrearTiendaValida();

        Assert.Throws<DominioException>(() =>
            tienda.ActualizarDatos("A", "+1 (555) 123-4567", "Moda"));

        Assert.Equal("Boutique Luna", tienda.Nombre);
        Assert.Equal("525512345678", tienda.TelefonoWhatsapp.Valor);
        Assert.Equal("Ropa", tienda.Rubro);
    }

    [Fact]
    public void ActualizarDatos_no_modifica_nada_si_el_rubro_es_invalido()
    {
        var tienda = CrearTiendaValida();
        var telefonoOriginal = tienda.TelefonoWhatsapp;

        Assert.Throws<DominioException>(() =>
            tienda.ActualizarDatos("Luna Nueva", "+1 (555) 123-4567", new string('r', Tienda.LongitudMaximaRubro + 1)));

        Assert.Equal("Boutique Luna", tienda.Nombre);
        Assert.Equal(telefonoOriginal, tienda.TelefonoWhatsapp);
        Assert.Equal("Ropa", tienda.Rubro);
    }

    [Theory]
    [InlineData(Moneda.L)]
    [InlineData(Moneda.MXN)]
    [InlineData(Moneda.USD)]
    public void CambiarMoneda_acepta_las_monedas_de_la_lista(Moneda moneda)
    {
        var tienda = Tienda.Crear(UsuarioId, "Boutique Luna", Moneda.MXN, "+52 55 1234 5678", null);

        tienda.CambiarMoneda(moneda);

        Assert.Equal(moneda, tienda.Moneda);
    }

    [Fact]
    public void CambiarMoneda_rechaza_un_valor_invalido_sin_modificar_la_tienda()
    {
        var tienda = CrearTiendaValida();

        var excepcion = Assert.Throws<DominioException>(() => tienda.CambiarMoneda((Moneda)99));

        Assert.Equal("La moneda no es válida.", excepcion.Message);
        Assert.Equal(Moneda.MXN, tienda.Moneda);
    }
}
