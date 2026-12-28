using Today.Domain.Excepciones;
using Today.Domain.Pedidos;

namespace Today.Application.Pedidos;

// Acepta sólo los nombres exactos del enum (sin distinguir por número ni por alias),
// igual que MonedaParser. El filtro vacío ("Todos") lo maneja ListarPedidosCasoDeUso.
internal static class EstadoPedidoParser
{
    public static string MensajeInvalido
    {
        get
        {
            var nombres = Enum.GetNames<EstadoPedido>();
            var opciones = nombres.Length == 1
                ? nombres[0]
                : $"{string.Join(", ", nombres[..^1])} o {nombres[^1]}";
            return $"El estado debe ser {opciones}.";
        }
    }

    public static EstadoPedido Parsear(string? texto)
    {
        var limpio = texto?.Trim() ?? string.Empty;

        if (limpio.Length == 0
            || !limpio.All(char.IsAsciiLetter)
            || !Enum.TryParse<EstadoPedido>(limpio, ignoreCase: false, out var estado)
            || !Enum.IsDefined(estado))
        {
            throw new DominioException(MensajeInvalido);
        }

        return estado;
    }
}
