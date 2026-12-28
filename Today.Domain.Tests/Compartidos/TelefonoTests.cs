using Today.Domain.Compartidos;
using Today.Domain.Excepciones;

namespace Today.Domain.Tests.Compartidos;

public class TelefonoTests
{
    [Theory]
    [InlineData("+52 55 1234 5678", "525512345678")]
    [InlineData("(504) 9999-8888", "50499998888")]
    [InlineData("1.555.123.4567", "15551234567")]
    [InlineData("  +52 (55) 1234-5678  ", "525512345678")]
    [InlineData("12345678", "12345678")]
    [InlineData("123456789012345", "123456789012345")]
    public void Acepta_telefonos_validos_y_quita_los_separadores(string texto, string esperado)
    {
        Assert.True(Telefono.TryCrear(texto, out var telefono));
        Assert.NotNull(telefono);
        Assert.Equal(esperado, telefono.Valor);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("1234567")]
    [InlineData("1234567890123456")]
    [InlineData("abc12345")]
    [InlineData("52551234a")]
    [InlineData("5255#1234")]
    [InlineData("5255/1234")]
    [InlineData("+52 55 1234 5678 ext 1")]
    [InlineData("٥٢٥٥١٢٣٤٥")]
    public void Rechaza_telefonos_invalidos(string? texto)
    {
        Assert.False(Telefono.TryCrear(texto, out var telefono));
        Assert.Null(telefono);
    }

    [Fact]
    public void Crear_lanza_la_excepcion_de_dominio_con_el_motivo()
    {
        var excepcion = Assert.Throws<DominioException>(() => Telefono.Crear("123"));

        Assert.Equal("El teléfono debe incluir el código de país y tener entre 8 y 15 dígitos.", excepcion.Message);
    }

    [Fact]
    public void Dos_telefonos_con_el_mismo_numero_son_iguales_aunque_cambien_los_separadores()
    {
        Assert.Equal(Telefono.Crear("+52 55 1234 5678"), Telefono.Crear("525512345678"));
        Assert.Equal("525512345678", Telefono.Crear("+52 55 1234 5678").ToString());
    }
}
