using System.Security.Claims;

namespace GymApp.Api.Services.Common;

/// <summary>Datos del usuario autenticado en el pedido actual, tomados del JWT.</summary>
public interface IUsuarioActual
{
    Guid? Id { get; }
    Guid IdRequerido { get; }

    /// <summary>Id del lector de acceso, si el pedido lo hizo un dispositivo.</summary>
    int? DispositivoId { get; }

    bool EsRol(string rol);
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

    public int? DispositivoId =>
        int.TryParse(accessor.HttpContext?.User.FindFirstValue("dispositivoId"), out var id) ? id : null;

    public bool EsRol(string rol) => accessor.HttpContext?.User.IsInRole(rol) ?? false;

    public Guid IdRequerido => Id ?? throw new SinPermisoException("No hay un usuario autenticado.");
}
