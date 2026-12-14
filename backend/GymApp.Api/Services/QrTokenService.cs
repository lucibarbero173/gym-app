using System.Security.Cryptography;
using System.Text;
using GymApp.Api.Services.Common;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace GymApp.Api.Services;

/// <summary>
/// QR dinámico: el servidor firma un token corto con el id del socio, el vencimiento y un número al azar.
/// Vence a los pocos segundos y se puede usar una sola vez, así una captura de pantalla no sirve.
/// Formato: "LD1.{socioId}.{expiraUnix}.{nonce}.{firma}" (solo caracteres ASCII, para que lo lea cualquier lector USB).
/// </summary>
public interface IQrTokenService
{
    (string Token, DateTime ExpiraUtc) Generar(int socioId);

    /// <summary>Devuelve el id del socio o un mensaje de error si el token no sirve. Si es válido, lo marca como usado.</summary>
    (int? SocioId, string? Error) ValidarYConsumir(string token);
}

public class QrTokenService : IQrTokenService
{
    private const string Prefijo = "LD1";
    private readonly byte[] _clave;
    private readonly int _validez;
    private readonly IMemoryCache _usados;
    private readonly IReloj _reloj;

    public QrTokenService(IOptions<JwtOptions> jwt, IOptions<GimnasioOptions> gimnasio, IMemoryCache cache, IReloj reloj)
    {
        // Clave propia derivada de la del JWT: no hace falta otro secreto en la configuración.
        _clave = HMACSHA256.HashData(Encoding.UTF8.GetBytes(jwt.Value.Key), Encoding.UTF8.GetBytes("gymapp-qr-v1"));
        _validez = gimnasio.Value.QrValidezSegundos;
        _usados = cache;
        _reloj = reloj;
    }

    public (string Token, DateTime ExpiraUtc) Generar(int socioId)
    {
        var expira = _reloj.AhoraUtc.AddSeconds(_validez);
        var nonce = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(8));
        var cuerpo = $"{Prefijo}.{socioId}.{new DateTimeOffset(expira).ToUnixTimeSeconds()}.{nonce}";
        return ($"{cuerpo}.{Firmar(cuerpo)}", expira);
    }

    public (int? SocioId, string? Error) ValidarYConsumir(string token)
    {
        var partes = token.Trim().Split('.');
        if (partes.Length != 5 || partes[0] != Prefijo
            || !int.TryParse(partes[1], out var socioId)
            || !long.TryParse(partes[2], out var expiraUnix))
            return (null, "Código QR no válido.");

        var cuerpo = string.Join('.', partes[..4]);
        var esperada = Encoding.ASCII.GetBytes(Firmar(cuerpo));
        if (!CryptographicOperations.FixedTimeEquals(esperada, Encoding.ASCII.GetBytes(partes[4])))
            return (null, "Código QR no válido.");

        var expira = DateTimeOffset.FromUnixTimeSeconds(expiraUnix).UtcDateTime;
        if (expira < _reloj.AhoraUtc)
            return (null, "El código QR venció. Mostrá el QR actualizado de la app.");

        // Un solo uso: se recuerda hasta que vence.
        var clave = $"qr:{partes[3]}";
        if (_usados.TryGetValue(clave, out _))
            return (null, "Este código QR ya se usó. Mostrá el QR actualizado de la app.");
        _usados.Set(clave, true, expira.AddSeconds(5));

        return (socioId, null);
    }

    private string Firmar(string cuerpo) =>
        WebEncoders.Base64UrlEncode(HMACSHA256.HashData(_clave, Encoding.UTF8.GetBytes(cuerpo))[..16]);
}
