using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymApp.Api.Controllers;

/// <summary>Datos del socio autenticado. Nunca recibe ids: el socio sale del JWT.</summary>
[ApiController]
[Route("api/mi")]
[Authorize(Roles = Roles.Socio)]
public class MiCuentaController(IMiCuentaService miCuenta) : ControllerBase
{
    [HttpGet("perfil")]
    public async Task<ActionResult<SocioDetalleDto>> ObtenerPerfil() => Ok(await miCuenta.ObtenerPerfilAsync());

    [HttpPut("perfil")]
    public async Task<ActionResult<SocioDetalleDto>> EditarPerfil(EditarMiPerfilRequest request) =>
        Ok(await miCuenta.EditarPerfilAsync(request));

    [HttpGet("membresias")]
    public async Task<ActionResult<IReadOnlyList<MembresiaDto>>> ListarMembresias() =>
        Ok(await miCuenta.ListarMembresiasAsync());

    [HttpGet("pagos")]
    public async Task<ActionResult<IReadOnlyList<PagoDto>>> ListarPagos() => Ok(await miCuenta.ListarPagosAsync());

    /// <summary>QR dinámico para entrar (vale pocos segundos y se usa una sola vez).</summary>
    [HttpGet("qr")]
    public async Task<ActionResult<QrSocioDto>> Qr() => Ok(await miCuenta.GenerarQrAsync());

    [HttpGet("asistencias")]
    public async Task<ActionResult<MisAsistenciasDto>> Asistencias() => Ok(await miCuenta.ListarAsistenciasAsync());

    [HttpPost("reenviar-confirmacion")]
    public async Task<IActionResult> ReenviarConfirmacion()
    {
        await miCuenta.ReenviarConfirmacionAsync();
        return NoContent();
    }
}
