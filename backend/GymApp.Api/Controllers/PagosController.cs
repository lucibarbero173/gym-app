using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymApp.Api.Controllers;

[ApiController]
[Route("api/pagos")]
[Authorize(Roles = Roles.Administrador)]
public class PagosController(IPagoService pagos) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ListadoPagosDto>> Listar(
        [FromQuery] DateOnly? desde, [FromQuery] DateOnly? hasta,
        [FromQuery] MedioPago? medio, [FromQuery] EstadoPago? estado) =>
        Ok(await pagos.ListarAsync(desde, hasta, medio, estado));

    [HttpPatch("{id:int}/confirmar")]
    public async Task<ActionResult<PagoDto>> Confirmar(int id) =>
        Ok(await pagos.ConfirmarAsync(id));

    [HttpPatch("{id:int}/anular")]
    public async Task<ActionResult<PagoDto>> Anular(int id, AnularPagoRequest request) =>
        Ok(await pagos.AnularAsync(id, request));
}
