using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services;
using GymApp.Api.Services.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymApp.Api.Controllers;

/// <summary>Gym Intelligence y riesgo de abandono (solo administración).</summary>
[ApiController]
[Route("api")]
[Authorize(Roles = Roles.Administrador)]
public class IntelligenceController(IIntelligenceService intelligence, IRiesgoService riesgo, IReloj reloj) : ControllerBase
{
    /// <param name="mes">yyyy-MM; por defecto, el mes actual.</param>
    [HttpGet("intelligence")]
    public async Task<ActionResult<IntelligenceDto>> Obtener([FromQuery] string? mes)
    {
        var hoy = reloj.Hoy;
        if (string.IsNullOrEmpty(mes)) return Ok(await intelligence.ObtenerAsync(hoy.Year, hoy.Month));
        if (!DateOnly.TryParseExact(mes + "-01", "yyyy-MM-dd", out var d))
            throw new ReglaNegocioException("El mes tiene que tener el formato aaaa-mm.");
        return Ok(await intelligence.ObtenerAsync(d.Year, d.Month));
    }

    [HttpGet("intelligence/serie")]
    public async Task<ActionResult<IReadOnlyList<IntelligenceMesDto>>> Serie([FromQuery] int meses = 12) =>
        Ok(await intelligence.SerieAsync(meses));

    [HttpGet("riesgo")]
    public async Task<ActionResult<IReadOnlyList<RiesgoSocioDto>>> Riesgo() => Ok(await riesgo.CalcularAsync());

    [HttpGet("socios/{socioId:int}/riesgo")]
    public async Task<ActionResult<RiesgoSocioDto>> RiesgoSocio(int socioId) => Ok(await riesgo.CalcularSocioAsync(socioId));
}
