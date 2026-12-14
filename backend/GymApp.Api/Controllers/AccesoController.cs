using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services;
using GymApp.Api.Services.Common;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymApp.Api.Controllers;

/// <summary>Control de acceso. Lo usan los lectores vinculados (sin persona) y los administradores.</summary>
[ApiController]
[Route("api/acceso")]
// Los roles van en cada endpoint: un [Authorize] de clase con roles se suma al de cada método.
[Authorize(AuthenticationSchemes = Esquemas)]
public class AccesoController(IAccesoService acceso) : ControllerBase
{
    private const string Esquemas = $"{JwtBearerDefaults.AuthenticationScheme},{DispositivoAuthHandler.Esquema}";
    private const string Lectores = $"{Roles.Administrador},{Roles.Dispositivo}";

    [HttpPost("qr")]
    [Authorize(Roles = Lectores)]
    public async Task<ActionResult<ResultadoAccesoDto>> Qr(AccesoQrRequest request) =>
        Ok(await acceso.IngresarPorQrAsync(request.Token));

    [HttpPost("dni")]
    [Authorize(Roles = Lectores)]
    public async Task<ActionResult<ResultadoAccesoDto>> Dni(AccesoDniRequest request) =>
        Ok(await acceso.IngresarPorDniAsync(request.Dni));

    /// <summary>Deja pasar a un socio sin aplicar las reglas. Queda en el Historial con el motivo.</summary>
    [HttpPost("manual/{socioId:int}")]
    [Authorize(Roles = Roles.Administrador)]
    public async Task<ActionResult<ResultadoAccesoDto>> Manual(int socioId, AccesoManualRequest request) =>
        Ok(await acceso.IngresoManualAsync(socioId, request.Motivo));

    /// <summary>Cuántas personas hay adentro. Lo puede ver cualquier usuario logueado o lector.</summary>
    [HttpGet("ocupacion")]
    public async Task<ActionResult<OcupacionDto>> Ocupacion() => Ok(await acceso.ObtenerOcupacionAsync());
}
