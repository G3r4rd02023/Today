using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Today.Application.Excepciones;
using Today.Domain.Excepciones;

namespace Today.API.Errores;

public sealed class ExcepcionesHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext contexto, Exception excepcion, CancellationToken ct)
    {
        var (estado, titulo) = excepcion switch
        {
            DominioException => (StatusCodes.Status400BadRequest, "Solicitud no válida."),
            TokenInvalidoException => (StatusCodes.Status400BadRequest, "Enlace no válido."),
            ConflictoException => (StatusCodes.Status409Conflict, "Conflicto con un recurso existente."),
            NoEncontradoException => (StatusCodes.Status404NotFound, "Recurso no encontrado."),
            CredencialesInvalidasException => (StatusCodes.Status401Unauthorized, "No autorizado."),
            _ => (0, string.Empty),
        };

        if (estado == 0)
        {
            return false;
        }

        contexto.Response.StatusCode = estado;

        await contexto.Response.WriteAsJsonAsync(
            new ProblemDetails
            {
                Status = estado,
                Title = titulo,
                Detail = excepcion.Message,
            },
            ct);

        return true;
    }
}
