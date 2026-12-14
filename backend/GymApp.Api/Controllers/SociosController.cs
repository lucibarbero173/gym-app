using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymApp.Api.Controllers;

[ApiController]
[Route("api/socios")]
[Authorize(Roles = Roles.Administrador)]
public class SociosController(
    ISocioService socios, IMembresiaService membresias, IPagoService pagos, IAsistenciaService asistencias, IAccesoService acceso) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PaginaDto<SocioListadoDto>>> Listar(
        [FromQuery] string? busqueda, [FromQuery] EstadoSocio? estado,
        [FromQuery] int pagina = 1, [FromQuery] int tamanioPagina = 20) =>
        Ok(await socios.ListarAsync(busqueda, estado, pagina, tamanioPagina));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<SocioDetalleDto>> Obtener(int id) =>
        Ok(await socios.ObtenerAsync(id));

    [HttpPost]
    public async Task<ActionResult<SocioDetalleDto>> Crear(CrearSocioRequest request)
    {
        var socio = await socios.CrearAsync(request);
        return CreatedAtAction(nameof(Obtener), new { id = socio.Id }, socio);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<SocioDetalleDto>> Editar(int id, EditarSocioRequest request) =>
        Ok(await socios.EditarAsync(id, request));

    [HttpPatch("{id:int}/estado")]
    public async Task<ActionResult<SocioDetalleDto>> CambiarEstado(int id, CambiarEstadoSocioRequest request) =>
        Ok(await socios.CambiarEstadoAsync(id, request));

    [HttpPut("{id:int}/apto")]
    public async Task<ActionResult<SocioDetalleDto>> CambiarApto(int id, CambiarAptoRequest request) =>
        Ok(await socios.CambiarAptoAsync(id, request.Vencimiento));

    [HttpGet("{id:int}/asistencias")]
    public async Task<ActionResult<PaginaDto<AsistenciaDto>>> ListarAsistencias(int id, [FromQuery] int pagina = 1) =>
        Ok(await asistencias.ListarAsync(null, null, id, pagina, 20));

    /// <summary>Si hoy podría entrar y por qué no.</summary>
    [HttpGet("{id:int}/acceso")]
    public async Task<ActionResult<EvaluacionAccesoDto>> EvaluarAcceso(int id) => Ok(await acceso.EvaluarAsync(id));

    [HttpPost("{id:int}/reenviar-confirmacion")]
    public async Task<IActionResult> ReenviarConfirmacion(int id)
    {
        await socios.ReenviarConfirmacionAsync(id);
        return NoContent();
    }

    [HttpGet("{socioId:int}/membresias")]
    public async Task<ActionResult<IReadOnlyList<MembresiaDto>>> ListarMembresias(int socioId) =>
        Ok(await membresias.ListarDeSocioAsync(socioId));

    [HttpGet("{socioId:int}/pagos")]
    public async Task<ActionResult<IReadOnlyList<PagoDto>>> ListarPagos(int socioId) =>
        Ok(await pagos.ListarDeSocioAsync(socioId));

    [HttpPost("{socioId:int}/membresias")]
    public async Task<ActionResult<MembresiaDto>> CrearMembresia(int socioId, CrearMembresiaRequest request)
    {
        var membresia = await membresias.CrearAsync(socioId, request);
        return CreatedAtAction(nameof(MembresiasController.Obtener), "Membresias", new { id = membresia.Id }, membresia);
    }
}
