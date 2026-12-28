namespace Today.Application.Abstracciones;

public interface IEmailSender
{
    Task EnviarRecuperacionContrasenaAsync(string destinatario, string nombre, string token, CancellationToken ct);
}
