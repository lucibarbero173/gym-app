using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymApp.Api.Controllers;

/// <summary>Certificado de aptitud física del socio autenticado.</summary>
[ApiController]
[Route("api/mi/apto")]
[Authorize(Roles = Roles.Socio)]
public class MiAptoController(IAptitudService aptitud) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<AptoDto>> Obtener() => Ok(await aptitud.MiAptoAsync());

    /// <summary>Sube un certificado: queda pendiente hasta que lo revisa la administración.</summary>
    [HttpPost]
    [RequestSizeLimit(ArchivoPrivado.LimitePedido)]
    [RequestFormLimits(MultipartBodyLengthLimit = ArchivoPrivado.LimitePedido)]
    public async Task<ActionResult<AptoDto>> Subir([FromForm] SubirCertificadoForm form) =>
        Ok(await aptitud.SubirMioAsync(form.Archivo.AEntrada(), form.Vencimiento));

    [HttpGet("{id:int}/archivo")]
    public async Task<IActionResult> Archivo(int id) => this.Devolver(await aptitud.AbrirMioAsync(id));
}
