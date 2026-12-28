using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using Today.Application.Abstracciones;

namespace Today.Infrastructure.Correo;

public sealed class SmtpEmailSender(
    IOptions<SmtpOpciones> smtp,
    IOptions<RecuperacionOpciones> recuperacion) : IEmailSender
{
    public async Task EnviarRecuperacionContrasenaAsync(
        string destinatario,
        string nombre,
        string token,
        CancellationToken ct)
    {
        var opciones = smtp.Value;
        var enlace = $"{recuperacion.Value.UrlRestablecer}?token={Uri.EscapeDataString(token)}";

        var mensaje = new MimeMessage();
        mensaje.From.Add(new MailboxAddress(opciones.RemitenteNombre, opciones.RemitenteEmail));
        mensaje.To.Add(new MailboxAddress(nombre, destinatario));
        mensaje.Subject = "Recupera tu contraseña de Today";
        mensaje.Body = new TextPart("html")
        {
            Text = $"""
                <p>Hola {System.Net.WebUtility.HtmlEncode(nombre)},</p>
                <p>Recibimos una solicitud para restablecer tu contraseña de Today.</p>
                <p><a href="{enlace}">Restablecer contraseña</a></p>
                <p>Este enlace caduca en 60 minutos y sólo puede usarse una vez.</p>
                <p>Si no fuiste tú, ignora este correo.</p>
                """,
        };

        using var cliente = new SmtpClient();
        await cliente.ConnectAsync(opciones.Host, opciones.Puerto, SecureSocketOptions.Auto, ct);

        if (!string.IsNullOrEmpty(opciones.Usuario))
        {
            await cliente.AuthenticateAsync(opciones.Usuario, opciones.Contrasena, ct);
        }

        await cliente.SendAsync(new SendRequest(mensaje), ct);
        await cliente.DisconnectAsync(true, ct);
    }
}
