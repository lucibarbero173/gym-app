using Microsoft.AspNetCore.Identity;

namespace GymApp.Api.Services.Common;

public static class IdentityResultExtensions
{
    /// <summary>Si el resultado de Identity falló, lanza un 400 con los mensajes.</summary>
    public static void AsegurarExito(this IdentityResult resultado)
    {
        if (resultado.Succeeded) return;
        var mensajes = resultado.Errors.Select(e => e.Description).ToArray();
        throw new ReglaNegocioException(string.Join(" ", mensajes));
    }
}
