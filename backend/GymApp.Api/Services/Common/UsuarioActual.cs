using System.Security.Claims;

namespace GymApp.Api.Services.Common;

/// <summary>Datos del usuario autenticado en el pedido actual, tomados del JWT.</summary>
public interface IUsuarioActual
{
    Guid? Id { get; }
    Guid IdRequerido { get; }
}

public class UsuarioActual(IHttpContextAccessor accessor) : IUsuarioActual
{
    public Guid? Id
    {
        get
        {
            var valor = accessor.HttpContext?.User.FindFirstValue("sub");
            return Guid.TryParse(valor, out var id) ? id : null;
        }
    }

    public Guid IdRequerido => Id ?? throw new SinPermisoException("No hay un usuario autenticado.");
}
