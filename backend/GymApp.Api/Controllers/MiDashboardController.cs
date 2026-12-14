using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymApp.Api.Controllers;

/// <summary>Dashboard personal y objetivos del socio autenticado.</summary>
[ApiController]
[Route("api/mi")]
[Authorize(Roles = Roles.Socio)]
public class MiDashboardController(IDashboardSocioService dashboard) : ControllerBase
{
    [HttpGet("dashboard")]
    public async Task<ActionResult<DashboardSocioDto>> Dashboard() => Ok(await dashboard.ObtenerAsync());

    [HttpGet("objetivos")]
    public async Task<ActionResult<ObjetivosDto>> Objetivos() => Ok(await dashboard.ObtenerObjetivosAsync());

    [HttpPut("objetivos")]
    public async Task<ActionResult<ObjetivosDto>> GuardarObjetivos(GuardarObjetivosRequest request) =>
        Ok(await dashboard.GuardarObjetivosAsync(request));
}
