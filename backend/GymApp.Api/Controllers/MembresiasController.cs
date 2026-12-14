using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymApp.Api.Controllers;

[ApiController]
[Route("api/membresias")]
[Authorize(Roles = Roles.Administrador)]
public class MembresiasController(IMembresiaService membresias, IPagoService pagos) : ControllerBase
{
    /// <summary>Listado de cuotas: vencidas, por vencer o con deuda.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<MembresiaDto>>> ListarCuotas([FromQuery] FiltroCuotas situacion) =>
        Ok(await membresias.ListarCuotasAsync(situacion));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<MembresiaDto>> Obtener(int id) =>
        Ok(await membresias.ObtenerAsync(id));

    [HttpPatch("{id:int}/cancelar")]
    public async Task<ActionResult<MembresiaDto>> Cancelar(int id) =>
        Ok(await membresias.CancelarAsync(id));

    [HttpGet("{id:int}/pagos")]
    public async Task<ActionResult<IReadOnlyList<PagoDto>>> ListarPagos(int id) =>
        Ok(await pagos.ListarDeMembresiaAsync(id));

    [HttpPost("{id:int}/pagos")]
    public async Task<ActionResult<PagoDto>> RegistrarPago(int id, RegistrarPagoRequest request)
    {
        var pago = await pagos.RegistrarAsync(id, request);
        return StatusCode(StatusCodes.Status201Created, pago);
    }
}
