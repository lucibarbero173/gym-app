using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymApp.Api.Controllers;

/// <summary>Datos del profesor autenticado. Nunca recibe ids: el profesor sale del JWT.</summary>
[ApiController]
[Route("api/profesor")]
[Authorize(Roles = Roles.Profesor)]
public class ProfesorPanelController(IProfesorService profesores, IAlumnoService alumnos) : ControllerBase
{
    [HttpGet("resumen")]
    public async Task<ActionResult<ResumenProfesorDto>> Resumen() => Ok(await alumnos.ResumenAsync());

    [HttpGet("perfil")]
    public async Task<ActionResult<ProfesorDto>> Perfil() => Ok(await profesores.ObtenerActualAsync());

    [HttpPut("horarios")]
    public async Task<ActionResult<ProfesorDto>> GuardarHorarios(GuardarHorariosRequest request) =>
        Ok(await profesores.GuardarMisHorariosAsync(request.Horarios));
}
