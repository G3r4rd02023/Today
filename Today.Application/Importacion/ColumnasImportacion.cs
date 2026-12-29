namespace Today.Application.Importacion;

public static class ColumnasImportacion
{
    public static IReadOnlyList<string> Pedidos { get; } =
        ["estado", "cliente", "monto", "teléfono", "fecha_entrega"];
}
