using GymApp.Api.DTOs;
using GymApp.Api.Hubs;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Options;
using GymApp.Api.Services.Common;

namespace GymApp.Api.Services;

/// <summary>Envía por SignalR los cambios de ocupación y los eventos de acceso.</summary>
public interface IAccesoNotificador
{
    Task OcupacionAsync(int adentro);
    Task EventoAsync(ResultadoAccesoDto resultado);
}

public class AccesoNotificador(IHubContext<OcupacionHub> hub, IOptions<GimnasioOptions> gimnasio, ILogger<AccesoNotificador> logger) : IAccesoNotificador
{
    public async Task OcupacionAsync(int adentro)
    {
        try
        {
            await hub.Clients.All.SendAsync("ocupacion", new OcupacionDto(adentro, gimnasio.Value.Capacidad));
        }
        catch (Exception ex)
        {
            // Una falla del tiempo real no debe impedir el ingreso.
            logger.LogWarning(ex, "No se pudo notificar la ocupación");
        }
    }

    public async Task EventoAsync(ResultadoAccesoDto resultado)
    {
        try
        {
            await hub.Clients.Group(OcupacionHub.GrupoAdmins).SendAsync("acceso", resultado);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "No se pudo notificar el evento de acceso");
        }
    }
}
