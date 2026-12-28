using Today.Domain.Excepciones;
using TelefonoVo = Today.Domain.Compartidos.Telefono;

namespace Today.Domain.Pedidos;

public class Pedido
{
    public const int LongitudMinimaCliente = 2;
    public const int LongitudMaximaCliente = 80;
    public const int LongitudMaximaNotas = 500;

    public Guid Id { get; private set; }
    public Guid TiendaId { get; private set; }
    public string ClienteNombre { get; private set; } = string.Empty;
    public TelefonoVo Telefono { get; private set; } = null!;
    public decimal Monto { get; private set; }
    public EstadoPedido Estado { get; private set; }
    public DateOnly FechaEntrega { get; private set; }
    public string? Notas { get; private set; }
    public OrigenPedido Origen { get; private set; }
    public DateTimeOffset CreadoEn { get; private set; }
    public DateTimeOffset? EliminadoEn { get; private set; }

    public bool EstaEliminado => EliminadoEn is not null;

    private Pedido()
    {
    }

    public static Pedido Crear(
        Guid tiendaId,
        string? clienteNombre,
        string? telefono,
        decimal monto,
        EstadoPedido estado,
        DateOnly fechaEntrega,
        string? notas,
        OrigenPedido origen,
        DateTimeOffset creadoEn)
    {
        if (tiendaId == Guid.Empty)
        {
            throw new DominioException("El pedido debe pertenecer a una tienda.");
        }

        ValidarEstado(estado);
        ValidarOrigen(origen);

        return new Pedido
        {
            Id = Guid.NewGuid(),
            TiendaId = tiendaId,
            ClienteNombre = ValidarCliente(clienteNombre),
            Telefono = TelefonoVo.Crear(telefono),
            Monto = ValidarMonto(monto),
            Estado = estado,
            FechaEntrega = ValidarFechaEntrega(fechaEntrega),
            Notas = ValidarNotas(notas),
            Origen = origen,
            CreadoEn = creadoEn,
        };
    }

    public void ActualizarDatos(
        string? clienteNombre,
        string? telefono,
        decimal monto,
        DateOnly fechaEntrega,
        string? notas)
    {
        AsegurarNoEliminado();

        // Se valida todo antes de asignar para no dejar el pedido a medio actualizar si algo falla.
        var clienteValidado = ValidarCliente(clienteNombre);
        var telefonoValidado = TelefonoVo.Crear(telefono);
        var montoValidado = ValidarMonto(monto);
        var fechaValidada = ValidarFechaEntrega(fechaEntrega);
        var notasValidadas = ValidarNotas(notas);

        ClienteNombre = clienteValidado;
        Telefono = telefonoValidado;
        Monto = montoValidado;
        FechaEntrega = fechaValidada;
        Notas = notasValidadas;
    }

    /// <summary>
    /// Cambia el estado del pedido y devuelve la entrada de historial correspondiente.
    /// Si el estado nuevo es el mismo que el actual no hace cambios y devuelve <c>null</c>.
    /// </summary>
    public HistorialEstadoPedido? CambiarEstado(EstadoPedido nuevoEstado, DateTimeOffset fecha)
    {
        ValidarEstado(nuevoEstado);
        AsegurarNoEliminado();

        if (nuevoEstado == Estado)
        {
            return null;
        }

        var estadoAnterior = Estado;
        Estado = nuevoEstado;

        return HistorialEstadoPedido.Crear(Id, estadoAnterior, nuevoEstado, fecha);
    }

    /// <summary>
    /// Borrado lógico: el pedido se oculta de las listas pero conserva su historial.
    /// Si ya estaba eliminado se conserva la primera fecha.
    /// </summary>
    public void Eliminar(DateTimeOffset fecha)
    {
        EliminadoEn ??= fecha;
    }

    private void AsegurarNoEliminado()
    {
        if (EstaEliminado)
        {
            throw new DominioException("No se puede modificar un pedido eliminado.");
        }
    }

    private static void ValidarEstado(EstadoPedido estado)
    {
        if (!Enum.IsDefined(estado))
        {
            throw new DominioException("El estado del pedido no es válido.");
        }
    }

    private static void ValidarOrigen(OrigenPedido origen)
    {
        if (!Enum.IsDefined(origen))
        {
            throw new DominioException("El origen del pedido no es válido.");
        }
    }

    private static string ValidarCliente(string? clienteNombre)
    {
        var limpio = clienteNombre?.Trim() ?? string.Empty;

        if (limpio.Length < LongitudMinimaCliente || limpio.Length > LongitudMaximaCliente)
        {
            throw new DominioException(
                $"El nombre del cliente debe tener entre {LongitudMinimaCliente} y {LongitudMaximaCliente} caracteres.");
        }

        return limpio;
    }

    private static decimal ValidarMonto(decimal monto)
    {
        if (monto <= 0)
        {
            throw new DominioException("El monto debe ser mayor que cero.");
        }

        if (decimal.Round(monto, 2) != monto)
        {
            throw new DominioException("El monto no puede tener más de dos decimales.");
        }

        return monto;
    }

    private static DateOnly ValidarFechaEntrega(DateOnly fechaEntrega)
    {
        if (fechaEntrega == default)
        {
            throw new DominioException("La fecha de entrega es obligatoria.");
        }

        return fechaEntrega;
    }

    private static string? ValidarNotas(string? notas)
    {
        var limpio = notas?.Trim() ?? string.Empty;

        if (limpio.Length > LongitudMaximaNotas)
        {
            throw new DominioException($"Las notas no pueden superar {LongitudMaximaNotas} caracteres.");
        }

        return limpio.Length == 0 ? null : limpio;
    }
}
