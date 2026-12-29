using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Today.API.Autenticacion;
using Today.Application.Importacion;
using Today.Application.Importacion.ConfirmarImportacion;
using Today.Application.Importacion.DescargarPlantillaImportacion;
using Today.Application.Abstracciones;
using Today.Domain.Excepciones;

namespace Today.API.Controllers;

[ApiController]
[Route("api/importacion")]
[Authorize]
public sealed class ImportacionController(
    DescargarPlantillaImportacionCasoDeUso descargarPlantilla,
    ILectorPedidosArchivo lectorPedidosArchivo,
    ConfirmarImportacionCasoDeUso confirmarImportacion) : ControllerBase
{
    private const long TamanoMaximoBytes = 5 * 1024 * 1024;
    private const int FilasMaximas = 2_000;

    [HttpGet("plantilla")]
    [Produces("text/csv")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public ActionResult DescargarPlantilla()
    {
        if (User.ObtenerUsuarioId() is not { })
        {
            return Unauthorized();
        }

        var archivo = descargarPlantilla.Ejecutar();
        return File(archivo.Contenido, archivo.TipoContenido, archivo.NombreArchivo);
    }

    [HttpPost("validar")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(TamanoMaximoBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = TamanoMaximoBytes)]
    [ProducesResponseType<ResultadoLecturaImportacion>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ResultadoLecturaImportacion>> Validar(
        IFormFile? archivo,
        CancellationToken ct)
    {
        if (User.ObtenerUsuarioId() is not { })
        {
            return Unauthorized();
        }

        if (archivo is null || archivo.Length == 0)
        {
            throw new DominioException("Debes seleccionar un archivo.");
        }

        if (archivo.Length > TamanoMaximoBytes)
        {
            throw new DominioException("El archivo no puede superar 5 MB.");
        }

        await using var contenido = archivo.OpenReadStream();
        return Ok(await lectorPedidosArchivo.LeerYValidarAsync(contenido, archivo.FileName, ct));
    }

    [HttpPost("confirmar")]
    [RequestSizeLimit(TamanoMaximoBytes)]
    [ProducesResponseType<ConfirmarImportacionRespuesta>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ConfirmarImportacionRespuesta>> Confirmar(
        [FromBody] ConfirmarImportacionSolicitud solicitud,
        CancellationToken ct)
    {
        if (User.ObtenerUsuarioId() is not { } usuarioId)
        {
            return Unauthorized();
        }

        if (solicitud.Filas is null || solicitud.Filas.Count > FilasMaximas)
        {
            throw new DominioException($"No puedes confirmar más de {FilasMaximas} filas.");
        }

        return Ok(await confirmarImportacion.EjecutarAsync(usuarioId, solicitud.Filas, ct));
    }
}

public sealed record ConfirmarImportacionSolicitud(
    IReadOnlyList<FilaPedidoImportacion>? Filas);
