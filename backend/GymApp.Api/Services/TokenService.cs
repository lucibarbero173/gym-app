using System.Security.Claims;
using System.Text;
using GymApp.Api.Services.Common;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace GymApp.Api.Services;

public interface ITokenService
{
    (string Token, DateTime ExpiraUtc) Generar(Guid usuarioId, string email, string nombre, string rol, int? socioId);
}

public class TokenService(IOptions<JwtOptions> opciones, IReloj reloj) : ITokenService
{
    private readonly JwtOptions _op = opciones.Value;

    public (string Token, DateTime ExpiraUtc) Generar(Guid usuarioId, string email, string nombre, string rol, int? socioId)
    {
        var expira = reloj.AhoraUtc.AddHours(_op.ExpiracionHoras);

        var claims = new Dictionary<string, object>
        {
            ["sub"] = usuarioId.ToString(),
            ["email"] = email,
            ["name"] = nombre,
            ["role"] = rol
        };
        if (socioId is not null) claims["socioId"] = socioId.Value.ToString();

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _op.Issuer,
            Audience = _op.Audience,
            Claims = claims,
            Expires = expira,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_op.Key)), SecurityAlgorithms.HmacSha256)
        };

        return (new JsonWebTokenHandler().CreateToken(descriptor), expira);
    }
}
