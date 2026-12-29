using Today.Domain.Pedidos;
using System.Text.Json.Serialization;

namespace Today.Application.Importacion;

public sealed record FilaPedidoImportacion(
    int NumeroFila,
    string Cliente,
    string Telefono,
    decimal Monto,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    EstadoPedido Estado,
    DateOnly FechaEntrega);

public sealed record ErrorFilaImportacion(
    int NumeroFila,
    string Columna,
    string Motivo);

public sealed record FilaImportacionConErrores(
    int NumeroFila,
    string Estado,
    string Cliente,
    string Monto,
    string Telefono,
    string FechaEntrega,
    IReadOnlyList<ErrorFilaImportacion> Errores);

public sealed record ResultadoLecturaImportacion(
    IReadOnlyList<FilaPedidoImportacion> Validas,
    IReadOnlyList<ErrorFilaImportacion> Errores,
    IReadOnlyList<FilaImportacionConErrores> FilasConErrores = null!);
