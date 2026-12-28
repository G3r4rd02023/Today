namespace Today.Application.Auth;

public sealed record SesionRespuesta(
    string Token,
    DateTimeOffset ExpiraEn,
    Guid UsuarioId,
    string Nombre,
    string Email);
