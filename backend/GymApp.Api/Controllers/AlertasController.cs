using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymApp.Api.Controllers;

/// <summary>El proceso diario de alertas: ver las últimas corridas y correrlo a mano.</summary>
[ApiController]
[Route("api/alertas")]
[Authorize(Roles = Roles.Administrador)]
public class AlertasController(IAlertasService alertas) : ControllerBase
{
    /// <summary>Corre las alertas ahora. No duplica avisos: los que ya se generaron hoy no se repiten.</summary>
    [HttpPost("ejecutar")]
    public async Task<ActionResult<EjecucionAlertasDto>> Ejecutar(CancellationToken ct) =>
        Ok(await alertas.EjecutarAsync(manual: true, ct));

    [HttpGet("ejecuciones")]
    public async Task<ActionResult<IReadOnlyList<EjecucionAlertasDto>>> Ejecuciones([FromQuery] int cantidad = 10) =>
        Ok(await alertas.UltimasEjecucionesAsync(cantidad));
}
