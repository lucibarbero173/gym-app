using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymApp.Api.Controllers;

/// <summary>Rutinas: los profesores ven todas y editan las suyas; el administrador puede todo.</summary>
[ApiController]
[Route("api/rutinas")]
[Authorize(Roles = $"{Roles.Administrador},{Roles.Profesor}")]
public class RutinasController(IRutinaService rutinas) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<RutinaListadoDto>>> Listar(
        [FromQuery] int? socioId, [FromQuery] int? profesorId, [FromQuery] EstadoRutina? estado, [FromQuery] bool mias = false) =>
        Ok(await rutinas.ListarAsync(socioId, profesorId, estado, mias));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<RutinaDto>> Obtener(int id) => Ok(await rutinas.ObtenerAsync(id));

    [HttpPost]
    public async Task<ActionResult<RutinaDto>> Crear(GuardarRutinaRequest request)
    {
        var rutina = await rutinas.CrearAsync(request);
        return CreatedAtAction(nameof(Obtener), new { id = rutina.Id }, rutina);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<RutinaDto>> Editar(int id, GuardarRutinaRequest request) => Ok(await rutinas.EditarAsync(id, request));

    /// <summary>Cambia el peso indicado de un ejercicio de la rutina.</summary>
    [HttpPatch("ejercicios/{rutinaEjercicioId:int}/peso")]
    public async Task<ActionResult<RutinaEjercicioDto>> ActualizarPeso(int rutinaEjercicioId, ActualizarPesoRequest request) =>
        Ok(await rutinas.ActualizarPesoAsync(rutinaEjercicioId, request.Peso!.Value));

    [HttpPost("{id:int}/activar")]
    public async Task<ActionResult<RutinaDto>> Activar(int id) => Ok(await rutinas.ActivarAsync(id));

    [HttpPost("{id:int}/finalizar")]
    public async Task<ActionResult<RutinaDto>> Finalizar(int id) => Ok(await rutinas.FinalizarAsync(id));

    [HttpPost("{id:int}/duplicar")]
    public async Task<ActionResult<RutinaDto>> Duplicar(int id, DuplicarRutinaRequest request) =>
        Ok(await rutinas.DuplicarAsync(id, request.SocioId!.Value));

    [HttpPost("{id:int}/reasignar")]
    [Authorize(Roles = Roles.Administrador)]
    public async Task<ActionResult<RutinaDto>> Reasignar(int id, ReasignarRutinaRequest request) =>
        Ok(await rutinas.ReasignarAsync(id, request.ProfesorId!.Value));

    /// <summary>Evolución de pesos del socio en los ejercicios de esta rutina.</summary>
    [HttpGet("{id:int}/progreso")]
    public async Task<ActionResult<IReadOnlyList<ProgresoEjercicioDto>>> Progreso(int id) => Ok(await rutinas.ProgresoAsync(id));
}
