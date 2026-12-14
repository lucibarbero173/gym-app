using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymApp.Api.Controllers;

/// <summary>Peso, medidas y fotos del socio autenticado. Nunca recibe el id del socio: sale del JWT.</summary>
[ApiController]
[Route("api/mi")]
[Authorize(Roles = Roles.Socio)]
public class MiEvolucionController(IEvolucionService evolucion) : ControllerBase
{
    [HttpGet("evolucion")]
    public async Task<ActionResult<EvolucionDto>> Evolucion() => Ok(await evolucion.ObtenerAsync());

    /// <summary>Guarda la medición del día indicado (si ya existe, la reemplaza).</summary>
    [HttpPost("mediciones")]
    public async Task<ActionResult<MedicionDto>> GuardarMedicion(GuardarMedicionRequest request) =>
        Ok(await evolucion.GuardarMedicionAsync(request));

    [HttpPut("mediciones/{id:int}")]
    public async Task<ActionResult<MedicionDto>> EditarMedicion(int id, GuardarMedicionRequest request) =>
        Ok(await evolucion.EditarMedicionAsync(id, request));

    [HttpDelete("mediciones/{id:int}")]
    public async Task<IActionResult> BorrarMedicion(int id)
    {
        await evolucion.BorrarMedicionAsync(id);
        return NoContent();
    }

    [HttpGet("fotos")]
    public async Task<ActionResult<IReadOnlyList<FotoDto>>> Fotos() => Ok(await evolucion.ListarFotosAsync());

    [HttpPost("fotos")]
    [RequestSizeLimit(ArchivoPrivado.LimitePedido)]
    [RequestFormLimits(MultipartBodyLengthLimit = ArchivoPrivado.LimitePedido)]
    public async Task<ActionResult<FotoDto>> SubirFoto([FromForm] SubirFotoForm form) =>
        Ok(await evolucion.SubirFotoAsync(form.Archivo.AEntrada(), form.Fecha, form.Pose));

    [HttpGet("fotos/{id:int}/archivo")]
    public async Task<IActionResult> ArchivoFoto(int id, [FromQuery] bool miniatura = false) =>
        this.Devolver(await evolucion.AbrirFotoAsync(id, miniatura));

    [HttpDelete("fotos/{id:int}")]
    public async Task<IActionResult> BorrarFoto(int id)
    {
        await evolucion.BorrarFotoAsync(id);
        return NoContent();
    }

    [HttpGet("privacidad")]
    public async Task<ActionResult<PrivacidadDto>> Privacidad() => Ok(await evolucion.ObtenerPrivacidadAsync());

    [HttpPut("privacidad")]
    public async Task<ActionResult<PrivacidadDto>> GuardarPrivacidad(PrivacidadDto request) =>
        Ok(await evolucion.GuardarPrivacidadAsync(request));
}
