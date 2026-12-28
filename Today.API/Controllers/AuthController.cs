using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Today.Application.Auth;
using Today.Application.Auth.IniciarSesion;
using Today.Application.Auth.RegistrarUsuario;
using Today.Application.Auth.RestablecerContrasena;
using Today.Application.Auth.SolicitarRecuperacion;

namespace Today.API.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    RegistrarUsuarioCasoDeUso registrarUsuario,
    IniciarSesionCasoDeUso iniciarSesion,
    SolicitarRecuperacionCasoDeUso solicitarRecuperacion,
    RestablecerContrasenaCasoDeUso restablecerContrasena) : ControllerBase
{
    [HttpPost("registro")]
    [AllowAnonymous]
    [ProducesResponseType<SesionRespuesta>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SesionRespuesta>> Registro(
        [FromBody] RegistrarUsuarioSolicitud solicitud,
        CancellationToken ct)
    {
        var sesion = await registrarUsuario.EjecutarAsync(solicitud, ct);
        return StatusCode(StatusCodes.Status201Created, sesion);
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType<SesionRespuesta>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<SesionRespuesta>> Login(
        [FromBody] IniciarSesionSolicitud solicitud,
        CancellationToken ct)
    {
        return Ok(await iniciarSesion.EjecutarAsync(solicitud, ct));
    }

    [HttpPost("recuperar")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> Recuperar(
        [FromBody] SolicitarRecuperacionSolicitud solicitud,
        CancellationToken ct)
    {
        await solicitarRecuperacion.EjecutarAsync(solicitud, ct);
        return Accepted();
    }

    [HttpPost("restablecer")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Restablecer(
        [FromBody] RestablecerContrasenaSolicitud solicitud,
        CancellationToken ct)
    {
        await restablecerContrasena.EjecutarAsync(solicitud, ct);
        return NoContent();
    }

    [HttpGet("yo")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public IActionResult Yo()
    {
        return Ok(new
        {
            usuarioId = User.FindFirst("sub")?.Value,
            email = User.FindFirst("email")?.Value,
            nombre = User.FindFirst("name")?.Value,
        });
    }
}
