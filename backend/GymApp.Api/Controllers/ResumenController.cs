using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymApp.Api.Controllers;

[ApiController]
[Route("api/resumen")]
[Authorize(Roles = Roles.Administrador)]
public class ResumenController(IResumenService resumen) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ResumenAdminDto>> Obtener() => Ok(await resumen.ObtenerAsync());

    /// <summary>Serie mensual para los gráficos del dashboard.</summary>
    [HttpGet("evolucion")]
    public async Task<ActionResult<IReadOnlyList<EvolucionMesDto>>> Evolucion([FromQuery] int meses = 6) =>
        Ok(await resumen.ObtenerEvolucionAsync(meses));
}
