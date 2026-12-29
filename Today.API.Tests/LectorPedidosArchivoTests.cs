using System.IO.Compression;
using System.Text;
using Today.Application.Abstracciones;
using Today.Application.Importacion;
using Today.Domain.Excepciones;
using Today.Domain.Pedidos;
using Today.Infrastructure.Importacion;

namespace Today.API.Tests;

public class LectorPedidosArchivoTests
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 28, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Lee_csv_fila_a_fila_normaliza_telefono_y_aplica_estado_pendiente_por_defecto()
    {
        var lector = CrearLector();

        var resultado = await lector.LeerYValidarAsync(
            CrearArchivo(
                "estado,cliente,monto,teléfono,fecha_entrega\r\n" +
                ",María Núñez,1234.50,+52 55 1234 5678,30/12/2026\r\n" +
                "Pagado,Carlos Gómez,99.99,+1-555-123-4567,2026-12-31\r\n"),
            "pedidos.csv",
            CancellationToken.None);

        Assert.Empty(resultado.Errores);
        Assert.Equal(2, resultado.Validas.Count);
        Assert.Equal(2, resultado.Validas[0].NumeroFila);
        Assert.Equal("525512345678", resultado.Validas[0].Telefono);
        Assert.Equal(EstadoPedido.Pendiente, resultado.Validas[0].Estado);
        Assert.Equal(new DateOnly(2026, 12, 30), resultado.Validas[0].FechaEntrega);
        Assert.Equal(EstadoPedido.Pagado, resultado.Validas[1].Estado);
    }

    [Fact]
    public async Task Devuelve_errores_por_fila_y_columna_sin_descartar_las_filas_validas()
    {
        var lector = CrearLector();
        var resultado = await lector.LeerYValidarAsync(
            CrearArchivo(
                "estado,cliente,monto,teléfono,fecha_entrega\r\n" +
                "Pendiente,Ana,100,123,2026-02-30\r\n" +
                "Pendiente,Bruno,200,+52 55 1234 5678,2026-12-30\r\n"),
            "pedidos.csv",
            CancellationToken.None);

        Assert.Single(resultado.Validas);
        Assert.Equal("Bruno", resultado.Validas[0].Cliente);
        Assert.Equal(2, resultado.Errores.Count);
        Assert.Contains(resultado.Errores, e =>
            e.NumeroFila == 2 && e.Columna == "teléfono");
        Assert.Contains(resultado.Errores, e =>
            e.NumeroFila == 2 && e.Columna == "fecha_entrega");
    }

    [Fact]
    public async Task Lee_xlsx_valido_con_las_columnas_de_la_plantilla()
    {
        var lector = CrearLector();

        var resultado = await lector.LeerYValidarAsync(
            CrearXlsxValido(),
            "pedidos.xlsx",
            CancellationToken.None);

        var fila = Assert.Single(resultado.Validas);
        Assert.Empty(resultado.Errores);
        Assert.Equal("María Núñez", fila.Cliente);
        Assert.Equal(123.45m, fila.Monto);
        Assert.Equal("525512345678", fila.Telefono);
        Assert.Equal(new DateOnly(2026, 12, 30), fila.FechaEntrega);
    }

    [Fact]
    public async Task Rechaza_columnas_inexactas_y_extensiones_no_soportadas()
    {
        var lector = CrearLector();

        var columnas = await Assert.ThrowsAsync<DominioException>(() =>
            lector.LeerYValidarAsync(
                CrearArchivo("cliente,monto\r\nAna,100\r\n"),
                "pedidos.csv",
                CancellationToken.None));
        Assert.Contains("teléfono", columnas.Message);

        var extension = await Assert.ThrowsAsync<DominioException>(() =>
            lector.LeerYValidarAsync(
                CrearArchivo("contenido"),
                "pedidos.txt",
                CancellationToken.None));
        Assert.Contains(".xlsx o .csv", extension.Message);
    }

    private static LectorPedidosArchivo CrearLector() => new(new RelojPruebas());

    private static MemoryStream CrearArchivo(string contenido) =>
        new(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(contenido)).ToArray());

    private static MemoryStream CrearXlsxValido()
    {
        var archivo = new MemoryStream();
        using (var zip = new ZipArchive(archivo, ZipArchiveMode.Create, leaveOpen: true))
        {
            AgregarEntrada(zip, "[Content_Types].xml", """
                <?xml version="1.0" encoding="UTF-8"?>
                <Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
                  <Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>
                  <Default Extension="xml" ContentType="application/xml"/>
                  <Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/>
                  <Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/>
                </Types>
                """);
            AgregarEntrada(zip, "_rels/.rels", """
                <?xml version="1.0" encoding="UTF-8"?>
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
                  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/>
                </Relationships>
                """);
            AgregarEntrada(zip, "xl/workbook.xml", """
                <?xml version="1.0" encoding="UTF-8"?>
                <workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">
                  <sheets><sheet name="Pedidos" sheetId="1" r:id="rId1"/></sheets>
                </workbook>
                """);
            AgregarEntrada(zip, "xl/_rels/workbook.xml.rels", """
                <?xml version="1.0" encoding="UTF-8"?>
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
                  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/>
                </Relationships>
                """);
            AgregarEntrada(zip, "xl/worksheets/sheet1.xml", """
                <?xml version="1.0" encoding="UTF-8"?>
                <worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">
                  <sheetData>
                    <row r="1">
                      <c r="A1" t="inlineStr"><is><t>estado</t></is></c>
                      <c r="B1" t="inlineStr"><is><t>cliente</t></is></c>
                      <c r="C1" t="inlineStr"><is><t>monto</t></is></c>
                      <c r="D1" t="inlineStr"><is><t>teléfono</t></is></c>
                      <c r="E1" t="inlineStr"><is><t>fecha_entrega</t></is></c>
                    </row>
                    <row r="2">
                      <c r="A2" t="inlineStr"><is><t>Pendiente</t></is></c>
                      <c r="B2" t="inlineStr"><is><t>María Núñez</t></is></c>
                      <c r="C2" t="n"><v>123.45</v></c>
                      <c r="D2" t="inlineStr"><is><t>+52 55 1234 5678</t></is></c>
                      <c r="E2" t="inlineStr"><is><t>2026-12-30</t></is></c>
                    </row>
                  </sheetData>
                </worksheet>
                """);
        }

        archivo.Position = 0;
        return archivo;
    }

    private static void AgregarEntrada(ZipArchive zip, string nombre, string contenido)
    {
        using var escritor = new StreamWriter(zip.CreateEntry(nombre).Open(), new UTF8Encoding(false));
        escritor.Write(contenido);
    }

    private sealed class RelojPruebas : IReloj
    {
        public DateTimeOffset Ahora => LectorPedidosArchivoTests.Ahora;

        public DateOnly ObtenerFechaLocal(string zonaHorariaId) =>
            DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(Ahora, TimeZoneInfo.FindSystemTimeZoneById(zonaHorariaId)).DateTime);
    }
}
