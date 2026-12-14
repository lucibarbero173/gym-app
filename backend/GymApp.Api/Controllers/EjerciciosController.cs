using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymApp.Api.Controllers;

/// <summary>Biblioteca de ejercicios: la mantienen los profesores y el administrador.</summary>
[ApiController]
[Route("api/ejercicios")]
[Authorize(Roles = $"{Roles.Administrador},{Roles.Profesor}")]
public class EjerciciosController(IEjercicioService ejercicios) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<EjercicioDto>>> Listar(
        [FromQuery] string? busqueda, [FromQuery] GrupoMuscular? grupo, [FromQuery] bool incluirInactivos = false) =>
        Ok(await ejercicios.ListarAsync(busqueda, grupo, incluirInactivos));

    [HttpPost]
    public async Task<ActionResult<EjercicioDto>> Crear(GuardarEjercicioRequest request) => Ok(await ejercicios.CrearAsync(request));

    [HttpPut("{id:int}")]
    public async Task<ActionResult<EjercicioDto>> Editar(int id, GuardarEjercicioRequest request) =>
        Ok(await ejercicios.EditarAsync(id, request));

    [HttpPatch("{id:int}/activo")]
    public async Task<ActionResult<EjercicioDto>> CambiarActivo(int id, CambiarActivoRequest request) =>
        Ok(await ejercicios.CambiarActivoAsync(id, request.Activo));
}
