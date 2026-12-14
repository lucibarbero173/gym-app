using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymApp.Api.Controllers;

/// <summary>Puntos, medallas, ranking, desafíos y premios del socio autenticado. El socio sale del JWT.</summary>
[ApiController]
[Route("api/mi/logros")]
[Authorize(Roles = Roles.Socio)]
public class MiGamificacionController(IGamificacionService gamificacion) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ResumenGamificacionDto>> Resumen() => Ok(await gamificacion.MiResumenAsync());

    [HttpGet("medallas")]
    public async Task<ActionResult<IReadOnlyList<MedallaProgresoDto>>> Medallas() => Ok(await gamificacion.MisMedallasAsync());

    /// <summary>Ranking del mes (yyyy-MM; por defecto, el actual).</summary>
    [HttpGet("ranking")]
    public async Task<ActionResult<RankingDto>> Ranking([FromQuery] string? mes)
    {
        var (anio, m) = GamificacionController.LeerMes(mes);
        return Ok(await gamificacion.RankingAsync(anio, m));
    }

    [HttpPut("ranking")]
    public async Task<ActionResult<RankingDto>> Participar(ParticiparRankingRequest request) =>
        Ok(await gamificacion.ParticiparRankingAsync(request.Ocultar));

    [HttpGet("desafios")]
    public async Task<ActionResult<IReadOnlyList<DesafioSocioDto>>> Desafios() => Ok(await gamificacion.MisDesafiosAsync());

    [HttpGet("movimientos")]
    public async Task<ActionResult<PaginaDto<MovimientoPuntosDto>>> Movimientos([FromQuery] int pagina = 1, [FromQuery] int tamanio = 20) =>
        Ok(await gamificacion.MisMovimientosAsync(pagina, tamanio));

    [HttpGet("premios")]
    public async Task<ActionResult<PremiosSocioDto>> Premios() => Ok(await gamificacion.PremiosAsync());

    [HttpGet("canjes")]
    public async Task<ActionResult<IReadOnlyList<CanjeDto>>> Canjes() => Ok(await gamificacion.MisCanjesAsync());

    [HttpPost("canjes")]
    public async Task<ActionResult<CanjeDto>> PedirCanje(PedirCanjeRequest request) => Ok(await gamificacion.PedirCanjeAsync(request.PremioId));

    [HttpPost("canjes/{id:int}/cancelar")]
    public async Task<ActionResult<CanjeDto>> CancelarCanje(int id) => Ok(await gamificacion.CancelarMiCanjeAsync(id));
}
