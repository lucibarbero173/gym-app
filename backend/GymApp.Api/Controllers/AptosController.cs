using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymApp.Api.Controllers;

/// <summary>Certificados de aptitud física, vistos por la administración (los profesores no tienen acceso).</summary>
[ApiController]
[Route("api")]
[Authorize(Roles = Roles.Administrador)]
public class AptosController(IAptitudService aptitud) : ControllerBase
{
    [HttpGet("socios/{socioId:int}/aptos")]
    public async Task<ActionResult<AptoDto>> Obtener(int socioId) => Ok(await aptitud.ObtenerAsync(socioId));

    /// <summary>Carga un certificado presentado en recepción: queda aprobado.</summary>
    [HttpPost("socios/{socioId:int}/aptos")]
    [RequestSizeLimit(ArchivoPrivado.LimitePedido)]
    [RequestFormLimits(MultipartBodyLengthLimit = ArchivoPrivado.LimitePedido)]
    public async Task<ActionResult<AptoDto>> Subir(int socioId, [FromForm] SubirCertificadoForm form) =>
        Ok(await aptitud.SubirAsync(socioId, form.Archivo.AEntrada(), form.Vencimiento));

    [HttpGet("aptos/pendientes")]
    public async Task<ActionResult<IReadOnlyList<CertificadoPendienteDto>>> Pendientes() => Ok(await aptitud.PendientesAsync());

    [HttpGet("aptos/{id:int}/archivo")]
    public async Task<IActionResult> Archivo(int id) => this.Devolver(await aptitud.AbrirAsync(id));

    [HttpPut("aptos/{id:int}/aprobar")]
    public async Task<ActionResult<AptoDto>> Aprobar(int id, AprobarCertificadoRequest request) =>
        Ok(await aptitud.AprobarAsync(id, request.Vencimiento));

    [HttpPut("aptos/{id:int}/rechazar")]
    public async Task<ActionResult<AptoDto>> Rechazar(int id, RechazarCertificadoRequest request) =>
        Ok(await aptitud.RechazarAsync(id, request.Motivo));
}
