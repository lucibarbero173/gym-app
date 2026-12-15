using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymApp.Api.Controllers;

/// <summary>Actividades del gimnasio (solo en la versión con actividades; si no, responde 404).</summary>
[ApiController]
[Route("api/actividades")]
[Authorize(Roles = Roles.Administrador)]
public class ActividadesController(IActividadService actividades) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ActividadDto>>> Listar([FromQuery] bool incluirInactivas = false) =>
        Ok(await actividades.ListarAsync(incluirInactivas));

    [HttpPost]
    public async Task<ActionResult<ActividadDto>> Crear(GuardarActividadRequest request) => Ok(await actividades.CrearAsync(request));

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ActividadDto>> Editar(int id, GuardarActividadRequest request) =>
        Ok(await actividades.EditarAsync(id, request));

    [HttpPatch("{id:int}/activo")]
    public async Task<ActionResult<ActividadDto>> CambiarActiva(int id, CambiarActivoRequest request) =>
        Ok(await actividades.CambiarActivaAsync(id, request.Activo));
}
