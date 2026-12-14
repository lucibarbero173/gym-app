using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymApp.Api.Controllers;

/// <summary>Rutina y entrenamientos del socio autenticado. Nunca recibe el id del socio: sale del JWT.</summary>
[ApiController]
[Route("api/mi")]
[Authorize(Roles = Roles.Socio)]
public class MiEntrenamientoController(IEntrenamientoService entrenamiento) : ControllerBase
{
    /// <summary>La rutina activa, o 204 si no tiene.</summary>
    [HttpGet("rutina")]
    public async Task<ActionResult<MiRutinaDto>> Rutina()
    {
        var rutina = await entrenamiento.ObtenerMiRutinaAsync();
        return rutina is null ? NoContent() : Ok(rutina);
    }

    [HttpPost("sesiones")]
    public async Task<ActionResult<ResultadoSesionDto>> RegistrarSesion(RegistrarSesionRequest request) =>
        Ok(await entrenamiento.RegistrarSesionAsync(request));

    [HttpGet("sesiones")]
    public async Task<ActionResult<IReadOnlyList<SesionDto>>> Sesiones() => Ok(await entrenamiento.ListarMisSesionesAsync());

    [HttpGet("progreso")]
    public async Task<ActionResult<IReadOnlyList<ProgresoEjercicioDto>>> ProgresoGeneral() => Ok(await entrenamiento.MiProgresoGeneralAsync());

    [HttpGet("ejercicios/{ejercicioId:int}/progreso")]
    public async Task<ActionResult<ProgresoEjercicioDto>> Progreso(int ejercicioId) => Ok(await entrenamiento.MiProgresoAsync(ejercicioId));
}
