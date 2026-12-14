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
public class AlumnosController(IAlumnoService alumnos, IEvolucionService evolucion) : ControllerBase
{
    /// <param name="todos">false: mis alumnos. true: buscar entre todos los socios activos (requiere búsqueda).</param>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AlumnoListadoDto>>> Listar([FromQuery] string? busqueda, [FromQuery] bool todos = false) =>
        Ok(await alumnos.ListarAsync(busqueda, todos));

    [HttpGet("{socioId:int}")]
    public async Task<ActionResult<AlumnoDto>> Obtener(int socioId) => Ok(await alumnos.ObtenerAsync(socioId));

    /// <summary>Racha y medallas (sin puntos): para que el profe pueda felicitarlo.</summary>
    [HttpGet("{socioId:int}/logros")]
    public async Task<ActionResult<GamificacionSocioDto>> Logros(int socioId) => Ok(await alumnos.LogrosAsync(socioId));

    /// <summary>Fotos de progreso de mi alumno, solo si las compartió. El admin no tiene acceso (dato de salud).</summary>
    [HttpGet("{socioId:int}/fotos")]
    [Authorize(Roles = Roles.Profesor)]
    public async Task<ActionResult<IReadOnlyList<FotoDto>>> Fotos(int socioId) =>
        Ok(await evolucion.ListarFotosDeAlumnoAsync(socioId));

    [HttpGet("{socioId:int}/fotos/{fotoId:int}/archivo")]
    [Authorize(Roles = Roles.Profesor)]
    public async Task<IActionResult> ArchivoFoto(int socioId, int fotoId, [FromQuery] bool miniatura = false) =>
        this.Devolver(await evolucion.AbrirFotoDeAlumnoAsync(socioId, fotoId, miniatura));
}
