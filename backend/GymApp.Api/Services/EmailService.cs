using System.Net;
using System.Net.Mail;
using GymApp.Api.Services.Common;
using Microsoft.Extensions.Options;

namespace GymApp.Api.Services;

/// <summary>
/// Envío de emails. La implementación se elige en Program.cs: SMTP (Gmail) si está configurado,
/// o un registro en el log si no. Para pasar a otro proveedor (Brevo, Resend...) alcanza con otra implementación.
/// </summary>
public interface IEmailService
{
    Task EnviarAsync(string destinatario, string asunto, string html, CancellationToken ct = default);
}

public class SmtpEmailService(IOptions<EmailOptions> opciones, ILogger<SmtpEmailService> logger) : IEmailService
{
    private readonly EmailOptions _op = opciones.Value;

    public async Task EnviarAsync(string destinatario, string asunto, string html, CancellationToken ct = default)
    {
        using var mensaje = new MailMessage
        {
            From = new MailAddress(_op.Usuario!, _op.NombreRemitente),
            Subject = asunto,
            Body = html,
            IsBodyHtml = true
        };
        mensaje.To.Add(destinatario);

        using var cliente = new SmtpClient(_op.Host, _op.Port)
        {
            EnableSsl = true,
            Credentials = new NetworkCredential(_op.Usuario, _op.Password)
        };

        await cliente.SendMailAsync(mensaje, ct);
        logger.LogInformation("Email enviado a {Destinatario}: {Asunto}", destinatario, asunto);
    }
}

/// <summary>Para desarrollo sin cuenta de Gmail configurada: escribe el email en la consola.</summary>
public class LogEmailService(ILogger<LogEmailService> logger) : IEmailService
{
    public Task EnviarAsync(string destinatario, string asunto, string html, CancellationToken ct = default)
    {
        logger.LogWarning(
            "Email NO enviado (Email:Usuario no configurado). Para: {Destinatario} | Asunto: {Asunto}\n{Html}",
            destinatario, asunto, html);
        return Task.CompletedTask;
    }
}
