using GymApp.Api.DTOs;
using GymApp.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymApp.Api.Controllers;

/// <summary>Las notificaciones internas del usuario logueado (cualquier rol): siempre las propias.</summary>
[ApiController]
[Route("api/notificaciones")]
[Authorize]
public class NotificacionesController(INotificacionService notificaciones) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PaginaDto<NotificacionDto>>> Listar(
        [FromQuery] int pagina = 1, [FromQuery] int tamanioPagina = 20, [FromQuery] bool soloSinLeer = false) =>
        Ok(await notificaciones.ListarMiasAsync(pagina, tamanioPagina, soloSinLeer));

    [HttpGet("cantidad")]
    public async Task<ActionResult<CantidadNotificacionesDto>> Cantidad() =>
        Ok(new CantidadNotificacionesDto(await notificaciones.SinLeerAsync()));

    [HttpPut("{id:long}/leida")]
    public async Task<IActionResult> MarcarLeida(long id)
    {
        await notificaciones.MarcarLeidaAsync(id);
        return NoContent();
    }

    [HttpPut("leer-todas")]
    public async Task<IActionResult> LeerTodas()
    {
        await notificaciones.LeerTodasAsync();
        return NoContent();
    }
}
