using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymApp.Api.Controllers;

/// <summary>Alta y administración de lectores de acceso.</summary>
[ApiController]
[Route("api/dispositivos")]
[Authorize(Roles = Roles.Administrador)]
public class DispositivosController(IDispositivoService dispositivos) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<DispositivoDto>>> Listar() => Ok(await dispositivos.ListarAsync());

    /// <summary>Crea el lector y devuelve su token de vinculación (se muestra una sola vez).</summary>
    [HttpPost]
    public async Task<ActionResult<DispositivoCreadoDto>> Crear(CrearDispositivoRequest request) =>
        StatusCode(StatusCodes.Status201Created, await dispositivos.CrearAsync(request.Nombre));

    [HttpPost("{id:int}/regenerar")]
    public async Task<ActionResult<DispositivoCreadoDto>> Regenerar(int id) => Ok(await dispositivos.RegenerarTokenAsync(id));

    [HttpPatch("{id:int}/activo")]
    public async Task<ActionResult<DispositivoDto>> CambiarActivo(int id, CambiarActivoRequest request) =>
        Ok(await dispositivos.CambiarActivoAsync(id, request.Activo));
}
