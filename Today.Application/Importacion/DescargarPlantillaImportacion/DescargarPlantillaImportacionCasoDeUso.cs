using System.Text;

namespace Today.Application.Importacion.DescargarPlantillaImportacion;

public sealed record ArchivoPlantillaImportacion(
    string NombreArchivo,
    string TipoContenido,
    byte[] Contenido);

public sealed class DescargarPlantillaImportacionCasoDeUso
{
    public const string NombreArchivo = "plantilla_pedidos.csv";
    public const string TipoContenido = "text/csv; charset=utf-8";

    public ArchivoPlantillaImportacion Ejecutar()
    {
        var encabezado = string.Join(',', ColumnasImportacion.Pedidos);
        var contenido = Encoding.UTF8.GetPreamble()
            .Concat(Encoding.UTF8.GetBytes(encabezado + "\r\n"))
            .ToArray();

        return new ArchivoPlantillaImportacion(NombreArchivo, TipoContenido, contenido);
    }
}
