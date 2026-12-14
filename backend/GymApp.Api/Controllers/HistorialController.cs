using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymApp.Api.Controllers;

/// <summary>Auditoría: qué cambió, quién lo hizo y cuándo.</summary>
[ApiController]
[Route("api/historial")]
[Authorize(Roles = Roles.Administrador)]
public class HistorialController(IHistorialService historial) : ControllerBase
{
    /// <param name="desde">Día (en la zona del gimnasio), inclusive.</param>
    /// <param name="hasta">Día (en la zona del gimnasio), inclusive.</param>
    [HttpGet]
    public async Task<ActionResult<PaginaDto<HistorialDto>>> Listar(
        [FromQuery] DateOnly? desde, [FromQuery] DateOnly? hasta, [FromQuery] int? socioId, [FromQuery] Guid? usuarioId,
        [FromQuery] string? entidad, [FromQuery] string? texto,
        [FromQuery] int pagina = 1, [FromQuery] int tamanioPagina = 30) =>
        Ok(await historial.ListarAsync(new FiltroHistorial(desde, hasta, socioId, usuarioId, entidad, texto), pagina, tamanioPagina));

    [HttpGet("filtros")]
    public async Task<ActionResult<FiltrosHistorialDto>> Filtros() => Ok(await historial.FiltrosAsync());
}
