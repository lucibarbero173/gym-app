using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymApp.Api.Controllers;

[ApiController]
[Route("api/planes")]
[Authorize(Roles = Roles.Administrador)]
public class PlanesController(IPlanService planes) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PlanDto>>> Listar([FromQuery] bool incluirInactivos = false) =>
        Ok(await planes.ListarAsync(incluirInactivos));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<PlanDto>> Obtener(int id) =>
        Ok(await planes.ObtenerAsync(id));

    [HttpPost]
    public async Task<ActionResult<PlanDto>> Crear(GuardarPlanRequest request)
    {
        var plan = await planes.CrearAsync(request);
        return CreatedAtAction(nameof(Obtener), new { id = plan.Id }, plan);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<PlanDto>> Editar(int id, GuardarPlanRequest request) =>
        Ok(await planes.EditarAsync(id, request));

    [HttpPatch("{id:int}/activo")]
    public async Task<ActionResult<PlanDto>> CambiarActivo(int id, CambiarActivoRequest request) =>
        Ok(await planes.CambiarActivoAsync(id, request.Activo));
}
