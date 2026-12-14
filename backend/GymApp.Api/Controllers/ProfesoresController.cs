using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymApp.Api.Controllers;

[ApiController]
[Route("api/profesores")]
// El rol va en cada endpoint: un [Authorize] de clase con roles se suma al de cada método,
// y la grilla de horarios también la ven los profesores.
[Authorize]
public class ProfesoresController(IProfesorService profesores) : ControllerBase
{
    [HttpGet]
    [Authorize(Roles = Roles.Administrador)]
    public async Task<ActionResult<IReadOnlyList<ProfesorDto>>> Listar([FromQuery] bool incluirInactivos = false) =>
        Ok(await profesores.ListarAsync(incluirInactivos));

    [HttpGet("{id:int}")]
    [Authorize(Roles = Roles.Administrador)]
    public async Task<ActionResult<ProfesorDto>> Obtener(int id) => Ok(await profesores.ObtenerAsync(id));

    [HttpPost]
    [Authorize(Roles = Roles.Administrador)]
    public async Task<ActionResult<ProfesorDto>> Crear(CrearProfesorRequest request)
    {
        var profesor = await profesores.CrearAsync(request);
        return CreatedAtAction(nameof(Obtener), new { id = profesor.Id }, profesor);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = Roles.Administrador)]
    public async Task<ActionResult<ProfesorDto>> Editar(int id, EditarProfesorRequest request) =>
        Ok(await profesores.EditarAsync(id, request));

    [HttpPatch("{id:int}/activo")]
    [Authorize(Roles = Roles.Administrador)]
    public async Task<ActionResult<ProfesorDto>> CambiarActivo(int id, CambiarActivoRequest request) =>
        Ok(await profesores.CambiarActivoAsync(id, request.Activo));

    [HttpPut("{id:int}/horarios")]
    [Authorize(Roles = Roles.Administrador)]
    public async Task<ActionResult<ProfesorDto>> GuardarHorarios(int id, GuardarHorariosRequest request) =>
        Ok(await profesores.GuardarHorariosAsync(id, request.Horarios));

    [HttpPost("{id:int}/reenviar-confirmacion")]
    [Authorize(Roles = Roles.Administrador)]
    public async Task<IActionResult> ReenviarConfirmacion(int id)
    {
        await profesores.ReenviarConfirmacionAsync(id);
        return NoContent();
    }

    /// <summary>Grilla semanal: qué profesor está en cada franja.</summary>
    [HttpGet("horarios")]
    [Authorize(Roles = $"{Roles.Administrador},{Roles.Profesor}")]
    public async Task<ActionResult<IReadOnlyList<FranjaHorarioDto>>> Horarios() => Ok(await profesores.ListarHorariosAsync());
}
