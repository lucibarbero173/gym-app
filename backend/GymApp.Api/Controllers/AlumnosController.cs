using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymApp.Api.Controllers;

/// <summary>Socios vistos por el profesor (sin datos sensibles).</summary>
[ApiController]
[Route("api/alumnos")]
[Authorize(Roles = $"{Roles.Administrador},{Roles.Profesor}")]
public class AlumnosController(IAlumnoService alumnos) : ControllerBase
{
    /// <param name="todos">false: mis alumnos. true: buscar entre todos los socios activos (requiere búsqueda).</param>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AlumnoListadoDto>>> Listar([FromQuery] string? busqueda, [FromQuery] bool todos = false) =>
        Ok(await alumnos.ListarAsync(busqueda, todos));

    [HttpGet("{socioId:int}")]
    public async Task<ActionResult<AlumnoDto>> Obtener(int socioId) => Ok(await alumnos.ObtenerAsync(socioId));
}
