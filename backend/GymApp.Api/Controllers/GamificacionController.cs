using System.Globalization;
using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services;
using GymApp.Api.Services.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymApp.Api.Controllers;

/// <summary>Configuración de medallas, desafíos y premios, y gestión de canjes.</summary>
[ApiController]
[Route("api/gamificacion")]
[Authorize(Roles = Roles.Administrador)]
public class GamificacionController(IGamificacionAdminService admin, IGamificacionService gamificacion) : ControllerBase
{
    internal static (int? Anio, int? Mes) LeerMes(string? mes)
    {
        if (string.IsNullOrWhiteSpace(mes)) return (null, null);
        if (!DateOnly.TryParseExact(mes + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
            throw new ReglaNegocioException("El mes tiene que tener el formato aaaa-mm.");
        return (d.Year, d.Month);
    }

    [HttpGet("ranking")]
    public async Task<ActionResult<RankingDto>> Ranking([FromQuery] string? mes)
    {
        var (anio, m) = LeerMes(mes);
        return Ok(await gamificacion.RankingAsync(anio, m));
    }

    [HttpGet("medallas")]
    public async Task<ActionResult<IReadOnlyList<MedallaDto>>> Medallas() => Ok(await admin.MedallasAsync());

    [HttpPost("medallas")]
    public async Task<ActionResult<MedallaDto>> CrearMedalla(GuardarMedallaRequest request) => Ok(await admin.CrearMedallaAsync(request));

    [HttpPut("medallas/{id:int}")]
    public async Task<ActionResult<MedallaDto>> EditarMedalla(int id, GuardarMedallaRequest request) => Ok(await admin.EditarMedallaAsync(id, request));

    [HttpGet("desafios")]
    public async Task<ActionResult<IReadOnlyList<DesafioDto>>> Desafios() => Ok(await admin.DesafiosAsync());

    [HttpPost("desafios")]
    public async Task<ActionResult<DesafioDto>> CrearDesafio(GuardarDesafioRequest request) => Ok(await admin.CrearDesafioAsync(request));

    [HttpPut("desafios/{id:int}")]
    public async Task<ActionResult<DesafioDto>> EditarDesafio(int id, GuardarDesafioRequest request) => Ok(await admin.EditarDesafioAsync(id, request));

    [HttpGet("desafios/{id:int}/cumplidos")]
    public async Task<ActionResult<IReadOnlyList<CumplidoDesafioDto>>> Cumplidos(int id) => Ok(await admin.CumplidosAsync(id));

    [HttpGet("premios")]
    public async Task<ActionResult<IReadOnlyList<PremioDto>>> Premios() => Ok(await admin.PremiosAsync());

    [HttpPost("premios")]
    public async Task<ActionResult<PremioDto>> CrearPremio(GuardarPremioRequest request) => Ok(await admin.CrearPremioAsync(request));

    [HttpPut("premios/{id:int}")]
    public async Task<ActionResult<PremioDto>> EditarPremio(int id, GuardarPremioRequest request) => Ok(await admin.EditarPremioAsync(id, request));

    [HttpGet("canjes")]
    public async Task<ActionResult<IReadOnlyList<CanjeDto>>> Canjes([FromQuery] EstadoCanje? estado) => Ok(await admin.CanjesAsync(estado));

    [HttpPost("canjes/{id:int}/entregar")]
    public async Task<ActionResult<CanjeDto>> Entregar(int id) => Ok(await admin.EntregarCanjeAsync(id));

    [HttpPost("canjes/{id:int}/cancelar")]
    public async Task<ActionResult<CanjeDto>> Cancelar(int id, CancelarCanjeRequest request) => Ok(await admin.CancelarCanjeAsync(id, request.Motivo));

    /// <summary>Puntos, racha y medallas de un socio (para su ficha).</summary>
    [HttpGet("/api/socios/{socioId:int}/logros")]
    public async Task<ActionResult<GamificacionSocioDto>> DeSocio(int socioId) => Ok(await gamificacion.DeSocioAsync(socioId, incluirPuntos: true));
}
