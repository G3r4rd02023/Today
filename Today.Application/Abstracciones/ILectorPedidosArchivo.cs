using Today.Application.Importacion;

namespace Today.Application.Abstracciones;

public interface ILectorPedidosArchivo
{
    Task<ResultadoLecturaImportacion> LeerYValidarAsync(
        Stream archivo,
        string nombreArchivo,
        CancellationToken ct);
}
