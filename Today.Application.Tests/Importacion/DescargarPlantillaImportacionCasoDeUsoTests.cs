using System.Text;
using Today.Application.Importacion;
using Today.Application.Importacion.DescargarPlantillaImportacion;

namespace Today.Application.Tests.Importacion;

public class DescargarPlantillaImportacionCasoDeUsoTests
{
    [Fact]
    public void Genera_csv_utf8_con_las_columnas_exactas_y_sin_filas_de_datos()
    {
        var casoDeUso = new DescargarPlantillaImportacionCasoDeUso();

        var archivo = casoDeUso.Ejecutar();
        var texto = Encoding.UTF8.GetString(archivo.Contenido);

        Assert.Equal("plantilla_pedidos.csv", archivo.NombreArchivo);
        Assert.Equal("text/csv; charset=utf-8", archivo.TipoContenido);
        Assert.Equal("\uFEFFestado,cliente,monto,teléfono,fecha_entrega\r\n", texto);
        Assert.Single(texto.Trim('\uFEFF', '\r', '\n').Split('\n'));
    }

    [Fact]
    public void Expone_las_columnas_de_importacion_como_contrato_compartido()
    {
        Assert.Equal(
            ["estado", "cliente", "monto", "teléfono", "fecha_entrega"],
            ColumnasImportacion.Pedidos);
    }
}
