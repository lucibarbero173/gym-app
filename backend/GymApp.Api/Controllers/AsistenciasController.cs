using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymApp.Api.Controllers;

[ApiController]
[Route("api/asistencias")]
[Authorize(Roles = Roles.Administrador)]
public class AsistenciasController(IAsistenciaService asistencias) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PaginaDto<AsistenciaDto>>> Listar(
        [FromQuery] DateOnly? desde, [FromQuery] DateOnly? hasta, [FromQuery] int? socioId,
        [FromQuery] int pagina = 1, [FromQuery] int tamanioPagina = 50) =>
        Ok(await asistencias.ListarAsync(desde, hasta, socioId, pagina, tamanioPagina));

    [HttpGet("adentro")]
    public async Task<ActionResult<IReadOnlyList<AsistenciaDto>>> Adentro() => Ok(await asistencias.ListarAdentroAsync());

    [HttpPost("{id:long}/salida")]
    public async Task<ActionResult<AsistenciaDto>> RegistrarSalida(long id) => Ok(await asistencias.RegistrarSalidaAsync(id));

    [HttpGet("rechazos")]
    public async Task<ActionResult<IReadOnlyList<IntentoAccesoDto>>> Rechazos([FromQuery] DateOnly? desde, [FromQuery] DateOnly? hasta) =>
        Ok(await asistencias.ListarIntentosAsync(desde, hasta));

    /// <summary>Visitas promedio por día de la semana y hora (horarios más concurridos).</summary>
    [HttpGet("concurrencia")]
    public async Task<ActionResult<ConcurrenciaDto>> Concurrencia([FromQuery] int semanas = 4) =>
        Ok(await asistencias.ObtenerConcurrenciaAsync(semanas));
}
