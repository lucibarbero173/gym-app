using System.Net;
using System.Text;
using GymApp.Api.Models;
using GymApp.Api.Services.Common;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;

namespace GymApp.Api.Services;

/// <summary>Emails relacionados con la cuenta: confirmar email y restablecer contraseña.</summary>
public interface IEmailCuentaService
{
    /// <summary>Envía el link de confirmación. Si falla el envío lo registra en el log y devuelve false (no corta la operación).</summary>
    Task<bool> EnviarConfirmacionAsync(ApplicationUser usuario, string nombre);

    Task<bool> EnviarRestablecerPasswordAsync(ApplicationUser usuario);

    /// <summary>Decodifica el token que viaja en el link (Base64Url).</summary>
    string DecodificarToken(string tokenCodificado);
}

public class EmailCuentaService(
    UserManager<ApplicationUser> userManager,
    IEmailService email,
    IOptions<FrontendOptions> frontend,
    ILogger<EmailCuentaService> logger) : IEmailCuentaService
{
    private readonly string _urlFront = frontend.Value.Url.TrimEnd('/');

    public async Task<bool> EnviarConfirmacionAsync(ApplicationUser usuario, string nombre)
    {
        var token = await userManager.GenerateEmailConfirmationTokenAsync(usuario);
        var link = $"{_urlFront}/confirmar-email?usuarioId={usuario.Id}&token={Codificar(token)}";

        var html = Plantilla(
            $"¡Hola {WebUtility.HtmlEncode(nombre)}!",
            "Para confirmar que este email es tuyo y poder recibir avisos de tu cuota y novedades del gimnasio, tocá el botón:",
            "Confirmar mi email",
            link,
            "Si no te inscribiste en el gimnasio, ignorá este mensaje.");

        return await EnviarSeguroAsync(usuario.Email!, "Confirmá tu email", html);
    }

    public async Task<bool> EnviarRestablecerPasswordAsync(ApplicationUser usuario)
    {
        var token = await userManager.GeneratePasswordResetTokenAsync(usuario);
        var link = $"{_urlFront}/restablecer-password?email={Uri.EscapeDataString(usuario.Email!)}&token={Codificar(token)}";

        var html = Plantilla(
            "Restablecer contraseña",
            "Recibimos un pedido para cambiar la contraseña de tu cuenta. Tocá el botón para elegir una nueva:",
            "Elegir nueva contraseña",
            link,
            "Si no lo pediste vos, ignorá este mensaje: tu contraseña sigue siendo la misma.");

        return await EnviarSeguroAsync(usuario.Email!, "Restablecer tu contraseña", html);
    }

    public string DecodificarToken(string tokenCodificado)
    {
        try
        {
            return Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(tokenCodificado));
        }
        catch (FormatException)
        {
            throw new ReglaNegocioException("El link no es válido o ya venció. Pedí uno nuevo.");
        }
    }

    private static string Codificar(string token) => WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));

    private async Task<bool> EnviarSeguroAsync(string destinatario, string asunto, string html)
    {
        try
        {
            await email.EnviarAsync(destinatario, asunto, html);
            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "No se pudo enviar el email '{Asunto}' a {Destinatario}", asunto, destinatario);
            return false;
        }
    }

    private static string Plantilla(string titulo, string texto, string boton, string link, string pie) => $"""
        <div style="font-family:Arial,sans-serif;max-width:480px;margin:auto;padding:24px;color:#1f2937">
          <h2 style="margin-top:0">{titulo}</h2>
          <p>{texto}</p>
          <p style="text-align:center;margin:32px 0">
            <a href="{WebUtility.HtmlEncode(link)}" style="background:#2563eb;color:#fff;padding:12px 24px;border-radius:8px;text-decoration:none;font-weight:bold">{boton}</a>
          </p>
          <p style="font-size:13px;color:#6b7280">Si el botón no funciona, copiá este link en el navegador:<br>{WebUtility.HtmlEncode(link)}</p>
          <p style="font-size:13px;color:#6b7280">{pie}</p>
        </div>
        """;
}
