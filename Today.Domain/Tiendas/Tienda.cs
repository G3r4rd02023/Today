using Today.Domain.Compartidos;
using Today.Domain.Excepciones;

namespace Today.Domain.Tiendas;

public class Tienda
{
    public const int LongitudMinimaNombre = 2;
    public const int LongitudMaximaNombre = 80;
    public const int LongitudMaximaRubro = 80;
    public const string ZonaHorariaPorDefecto = "America/Mexico_City";

    public Guid Id { get; private set; }
    public Guid UsuarioId { get; private set; }
    public string Nombre { get; private set; } = string.Empty;
    public Moneda Moneda { get; private set; }
    public Telefono TelefonoWhatsapp { get; private set; } = null!;
    public string? Rubro { get; private set; }
    public string ZonaHorariaId { get; private set; } = ZonaHorariaPorDefecto;

    private Tienda()
    {
    }

    public static Tienda Crear(
        Guid usuarioId,
        string? nombre,
        Moneda moneda,
        string? telefonoWhatsapp,
        string? rubro,
        string? zonaHorariaId = null)
    {
        if (usuarioId == Guid.Empty)
        {
            throw new DominioException("La tienda debe pertenecer a un usuario.");
        }

        if (!Enum.IsDefined(moneda))
        {
            throw new DominioException("La moneda no es válida.");
        }

        return new Tienda
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            Nombre = ValidarNombre(nombre),
            Moneda = moneda,
            TelefonoWhatsapp = Telefono.Crear(telefonoWhatsapp),
            Rubro = ValidarRubro(rubro),
            ZonaHorariaId = ValidarZonaHoraria(zonaHorariaId),
        };
    }

    public void CambiarZonaHoraria(string? zonaHorariaId)
    {
        ZonaHorariaId = ValidarZonaHoraria(zonaHorariaId);
    }

    public void ActualizarDatos(string? nombre, string? telefonoWhatsapp, string? rubro)
    {
        // Se valida todo antes de asignar para no dejar la entidad a medio actualizar si algo falla.
        var nombreValidado = ValidarNombre(nombre);
        var telefonoValidado = Telefono.Crear(telefonoWhatsapp);
        var rubroValidado = ValidarRubro(rubro);

        Nombre = nombreValidado;
        TelefonoWhatsapp = telefonoValidado;
        Rubro = rubroValidado;
    }

    // La regla de "no cambiar la moneda con pedidos existentes" se aplica en el caso de uso,
    // porque necesita consultar los pedidos de la tienda.
    public void CambiarMoneda(Moneda moneda)
    {
        if (!Enum.IsDefined(moneda))
        {
            throw new DominioException("La moneda no es válida.");
        }

        Moneda = moneda;
    }

    private static string ValidarNombre(string? nombre)
    {
        var limpio = nombre?.Trim() ?? string.Empty;

        if (limpio.Length < LongitudMinimaNombre || limpio.Length > LongitudMaximaNombre)
        {
            throw new DominioException(
                $"El nombre de la tienda debe tener entre {LongitudMinimaNombre} y {LongitudMaximaNombre} caracteres.");
        }

        return limpio;
    }

    private static string? ValidarRubro(string? rubro)
    {
        var limpio = rubro?.Trim() ?? string.Empty;

        if (limpio.Length > LongitudMaximaRubro)
        {
            throw new DominioException($"El rubro no puede superar {LongitudMaximaRubro} caracteres.");
        }

        return limpio.Length == 0 ? null : limpio;
    }

    private static string ValidarZonaHoraria(string? zonaHorariaId)
    {
        var limpio = zonaHorariaId?.Trim();
        return string.IsNullOrWhiteSpace(limpio) ? ZonaHorariaPorDefecto : limpio;
    }
}
