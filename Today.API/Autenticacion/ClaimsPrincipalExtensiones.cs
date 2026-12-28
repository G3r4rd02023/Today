using System.Security.Claims;

namespace Today.API.Autenticacion;

public static class ClaimsPrincipalExtensiones
{
    // El id del usuario viaja en el claim "sub" del JWT (MapInboundClaims = false).
    public static Guid? ObtenerUsuarioId(this ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirst("sub")?.Value, out var usuarioId) ? usuarioId : null;
}
