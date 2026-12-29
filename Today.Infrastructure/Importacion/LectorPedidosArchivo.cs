using System.Globalization;
using System.Text;
using ExcelDataReader;
using Today.Application.Abstracciones;
using Today.Application.Importacion;
using Today.Domain.Excepciones;
using Today.Domain.Pedidos;
using Today.Domain.Compartidos;

namespace Today.Infrastructure.Importacion;

public sealed class LectorPedidosArchivo(IReloj reloj) : ILectorPedidosArchivo
{
    public const long TamanoMaximoBytes = 5 * 1024 * 1024;
    public const int FilasMaximas = 2_000;

    private static readonly CultureInfo CulturaEspanol = CultureInfo.GetCultureInfo("es-MX");

    public async Task<ResultadoLecturaImportacion> LeerYValidarAsync(
        Stream archivo,
        string nombreArchivo,
        CancellationToken ct)
    {
        if (archivo is null)
        {
            throw new ArgumentNullException(nameof(archivo));
        }

        if (archivo.CanSeek && archivo.Length > TamanoMaximoBytes)
        {
            throw new DominioException("El archivo no puede superar 5 MB.");
        }

        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

        using var lector = CrearLector(archivo, nombreArchivo);
        ValidarEncabezados(lector);

        var validas = new List<FilaPedidoImportacion>();
        var errores = new List<ErrorFilaImportacion>();
        var filasConErrores = new List<FilaImportacionConErrores>();
        var numeroFila = 1;

        while (lector.Read())
        {
            ct.ThrowIfCancellationRequested();
            numeroFila++;

            if (numeroFila > FilasMaximas + 1)
            {
                throw new DominioException($"El archivo no puede contener más de {FilasMaximas} filas.");
            }

            if (FilaVacia(lector))
            {
                continue;
            }

            var fila = ValidarFila(lector, numeroFila, errores, filasConErrores);
            if (fila is not null)
            {
                validas.Add(fila);
            }
        }

        return await Task.FromResult(new ResultadoLecturaImportacion(validas, errores, filasConErrores));
    }

    private static IExcelDataReader CrearLector(Stream archivo, string nombreArchivo)
    {
        var extension = Path.GetExtension(nombreArchivo).ToLowerInvariant();
        var configuracion = new ExcelReaderConfiguration
        {
            LeaveOpen = true,
            FallbackEncoding = Encoding.UTF8,
            AutodetectSeparators = [',', ';', '\t'],
            TrimWhiteSpace = true,
        };

        return extension switch
        {
            ".csv" => ExcelReaderFactory.CreateCsvReader(archivo, configuracion),
            ".xlsx" => ExcelReaderFactory.CreateOpenXmlReader(archivo, configuracion),
            _ => throw new DominioException("Sólo se admiten archivos .xlsx o .csv."),
        };
    }

    private static void ValidarEncabezados(IExcelDataReader lector)
    {
        if (!lector.Read())
        {
            throw new DominioException("El archivo no contiene encabezados.");
        }

        var encabezados = Enumerable.Range(0, lector.FieldCount)
            .Select(indice => NormalizarEncabezado(lector.GetValue(indice)?.ToString()))
            .ToArray();
        var esperados = ColumnasImportacion.Pedidos;

        var faltantes = esperados
            .Where(esperado => !encabezados.Contains(esperado, StringComparer.Ordinal))
            .ToArray();
        var sobrantes = encabezados
            .Where(encabezado => !esperados.Contains(encabezado, StringComparer.Ordinal))
            .ToArray();

        if (faltantes.Length > 0 || sobrantes.Length > 0 || encabezados.Length != esperados.Count)
        {
            var detalleFaltantes = faltantes.Length == 0 ? string.Empty : $" Faltan: {string.Join(", ", faltantes)}.";
            var detalleSobrantes = sobrantes.Length == 0 ? string.Empty : $" Sobran: {string.Join(", ", sobrantes)}.";
            throw new DominioException(
                $"El archivo debe contener exactamente las columnas: {string.Join(", ", esperados)}.{detalleFaltantes}{detalleSobrantes}");
        }
    }

    private FilaPedidoImportacion? ValidarFila(
        IExcelDataReader lector,
        int numeroFila,
        ICollection<ErrorFilaImportacion> errores,
        ICollection<FilaImportacionConErrores> filasConErrores)
    {
        var estadoTexto = Texto(lector, 0);
        var cliente = Texto(lector, 1);
        var telefonoTexto = Texto(lector, 3);
        var montoTexto = Texto(lector, 2);
        var fechaTexto = Texto(lector, 4);
        var erroresFila = new List<ErrorFilaImportacion>();

        var estado = ParsearEstado(estadoTexto, numeroFila, erroresFila);
        if (string.IsNullOrWhiteSpace(cliente) || cliente.Trim().Length is < Pedido.LongitudMinimaCliente or > Pedido.LongitudMaximaCliente)
        {
            erroresFila.Add(new ErrorFilaImportacion(
                numeroFila,
                "cliente",
                $"El nombre del cliente debe tener entre {Pedido.LongitudMinimaCliente} y {Pedido.LongitudMaximaCliente} caracteres."));
        }

        Telefono? telefono = null;
        if (!Telefono.TryCrear(telefonoTexto, out telefono))
        {
            erroresFila.Add(new ErrorFilaImportacion(
                numeroFila,
                "teléfono",
                "El teléfono debe incluir el código de país y tener entre 8 y 15 dígitos."));
        }

        decimal monto = 0;
        if (!Decimal.TryParse(montoTexto, NumberStyles.Number, CulturaEspanol, out monto)
            && !Decimal.TryParse(montoTexto, NumberStyles.Number, CultureInfo.InvariantCulture, out monto))
        {
            erroresFila.Add(new ErrorFilaImportacion(numeroFila, "monto", "El monto no es válido."));
        }
        else if (monto <= 0)
        {
            erroresFila.Add(new ErrorFilaImportacion(numeroFila, "monto", "El monto debe ser mayor que cero."));
        }
        else if (Decimal.Round(monto, 2) != monto)
        {
            erroresFila.Add(new ErrorFilaImportacion(numeroFila, "monto", "El monto no puede tener más de dos decimales."));
        }

        DateOnly fecha = default;
        if (!DateOnly.TryParseExact(
                fechaTexto,
                ["dd/MM/yyyy", "yyyy-MM-dd"],
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out fecha))
        {
            erroresFila.Add(new ErrorFilaImportacion(numeroFila, "fecha_entrega", "La fecha no es válida."));
        }

        if (erroresFila.Count > 0)
        {
            foreach (var error in erroresFila)
            {
                errores.Add(error);
            }

            filasConErrores.Add(new FilaImportacionConErrores(
                numeroFila,
                estadoTexto,
                cliente,
                montoTexto,
                telefonoTexto,
                fechaTexto,
                erroresFila));
            return null;
        }

        // La entidad de dominio sigue siendo la autoridad final; aquí sólo se valida y no se persiste.
        _ = Pedido.Crear(
            Guid.NewGuid(),
            cliente,
            telefono!.Valor,
            monto,
            estado,
            fecha,
            null,
            OrigenPedido.Excel,
            reloj.Ahora);

        return new FilaPedidoImportacion(
            numeroFila,
            cliente.Trim(),
            telefono.Valor,
            monto,
            estado,
            fecha);
    }

    private static EstadoPedido ParsearEstado(
        string? texto,
        int numeroFila,
        ICollection<ErrorFilaImportacion> errores)
    {
        var limpio = texto?.Trim() ?? string.Empty;
        if (limpio.Length == 0)
        {
            return EstadoPedido.Pendiente;
        }

        if (Enum.TryParse<EstadoPedido>(limpio, ignoreCase: false, out var estado)
            && Enum.IsDefined(estado)
            && limpio.All(char.IsAsciiLetter))
        {
            return estado;
        }

        errores.Add(new ErrorFilaImportacion(
            numeroFila,
            "estado",
            "El estado debe ser Pendiente, Pagado o Entregado."));
        return EstadoPedido.Pendiente;
    }

    private static bool FilaVacia(IExcelDataReader lector) =>
        Enumerable.Range(0, Math.Min(lector.FieldCount, ColumnasImportacion.Pedidos.Count))
            .All(indice => string.IsNullOrWhiteSpace(Texto(lector, indice)));

    private static string Texto(IExcelDataReader lector, int indice)
    {
        var valor = lector.GetValue(indice);
        return valor switch
        {
            null => string.Empty,
            DateTime fecha => fecha.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            DateOnly fecha => fecha.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            IFormattable formateable when valor is not string =>
                formateable.ToString(null, CultureInfo.InvariantCulture) ?? string.Empty,
            _ => valor.ToString()?.Trim() ?? string.Empty,
        };
    }

    private static string NormalizarEncabezado(string? encabezado) =>
        (encabezado ?? string.Empty).Trim('\uFEFF', ' ', '\t');
}
