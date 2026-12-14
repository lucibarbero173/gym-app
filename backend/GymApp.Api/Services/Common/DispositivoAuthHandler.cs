using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using GymApp.Api.Data;
using GymApp.Api.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GymApp.Api.Services.Common;

/// <summary>
/// Autenticación de lectores de acceso: header X-Dispositivo-Token con el token entregado al vincularlo.
/// El dispositivo queda con el "rol" Dispositivo, que solo habilita los endpoints de acceso.
/// </summary>
public class DispositivoAuthHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    AppDbContext db) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string Esquema = "Dispositivo";
    public const string Header = "X-Dispositivo-Token";

    public static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(Header, out var valor) || string.IsNullOrWhiteSpace(valor))
            return AuthenticateResult.NoResult();

        var hash = Hash(valor.ToString().Trim());
        var dispositivo = await db.Dispositivos.FirstOrDefaultAsync(d => d.TokenHash == hash);
        if (dispositivo is null || !dispositivo.Activo)
            return AuthenticateResult.Fail("Dispositivo no vinculado o desactivado.");

        // Registra la última conexión, como mucho una vez por minuto.
        var ahora = DateTime.UtcNow;
        if (dispositivo.UltimaConexion is null || ahora - dispositivo.UltimaConexion > TimeSpan.FromMinutes(1))
        {
            dispositivo.UltimaConexion = ahora;
            await db.SaveChangesAsync();
        }

        var identidad = new ClaimsIdentity(
        [
            new Claim("dispositivoId", dispositivo.Id.ToString()),
            new Claim("name", dispositivo.Nombre),
            new Claim("role", Roles.Dispositivo)
        ], Esquema, "name", "role");

        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identidad), Esquema));
    }
}
