using GymApp.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace GymApp.Api.Hubs;

/// <summary>
/// Tiempo real del acceso. Todos los usuarios logueados reciben "ocupacion" (cuántos hay adentro);
/// los administradores además reciben "acceso" con cada entrada, salida o rechazo.
/// </summary>
[Authorize]
public class OcupacionHub : Hub
{
    public const string Ruta = "/hubs/ocupacion";
    public const string GrupoAdmins = "admins";

    public override async Task OnConnectedAsync()
    {
        if (Context.User?.IsInRole(Roles.Administrador) == true)
            await Groups.AddToGroupAsync(Context.ConnectionId, GrupoAdmins);
        await base.OnConnectedAsync();
    }
}
