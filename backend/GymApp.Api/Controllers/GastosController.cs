using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymApp.Api.Controllers;

/// <summary>Gastos del gimnasio y sus categorías (solo administración).</summary>
[ApiController]
[Route("api/gastos")]
[Authorize(Roles = Roles.Administrador)]
public class GastosController(IGastoService gastos) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ListadoGastosDto>> Listar(
        [FromQuery] DateOnly desde, [FromQuery] DateOnly hasta, [FromQuery] int? categoriaId,
        [FromQuery] string? texto, [FromQuery] bool incluirAnulados = false) =>
        Ok(await gastos.ListarAsync(desde, hasta, categoriaId, texto, incluirAnulados));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<GastoDto>> Obtener(int id) => Ok(await gastos.ObtenerAsync(id));

    [HttpPost]
    public async Task<ActionResult<GastoDto>> Crear(GuardarGastoRequest request)
    {
        var gasto = await gastos.CrearAsync(request);
        return CreatedAtAction(nameof(Obtener), new { id = gasto.Id }, gasto);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<GastoDto>> Editar(int id, GuardarGastoRequest request) => Ok(await gastos.EditarAsync(id, request));

    [HttpPut("{id:int}/anular")]
    public async Task<ActionResult<GastoDto>> Anular(int id, AnularGastoRequest request) => Ok(await gastos.AnularAsync(id, request.Motivo));

    [HttpPost("{id:int}/comprobante")]
    [RequestSizeLimit(ArchivoPrivado.LimitePedido)]
    [RequestFormLimits(MultipartBodyLengthLimit = ArchivoPrivado.LimitePedido)]
    public async Task<ActionResult<GastoDto>> SubirComprobante(int id, [FromForm] SubirComprobanteForm form) =>
        Ok(await gastos.SubirComprobanteAsync(id, form.Archivo.AEntrada()));

    [HttpGet("{id:int}/comprobante")]
    public async Task<IActionResult> Comprobante(int id) => this.Devolver(await gastos.AbrirComprobanteAsync(id));

    /// <summary>Gastos fijos del mes anterior que todavía no se cargaron en este mes.</summary>
    [HttpGet("fijos/{anio:int}/{mes:int}")]
    public async Task<ActionResult<IReadOnlyList<GastoFijoPropuestoDto>>> FijosPendientes(int anio, int mes) =>
        Ok(await gastos.FijosPendientesAsync(anio, mes));

    [HttpPost("fijos/{anio:int}/{mes:int}")]
    public async Task<ActionResult<IReadOnlyList<GastoDto>>> CargarFijos(int anio, int mes, CargarGastosFijosRequest request) =>
        Ok(await gastos.CargarFijosAsync(anio, mes, request));

    [HttpGet("categorias")]
    public async Task<ActionResult<IReadOnlyList<CategoriaGastoDto>>> Categorias() => Ok(await gastos.CategoriasAsync());

    [HttpPost("categorias")]
    public async Task<ActionResult<CategoriaGastoDto>> CrearCategoria(GuardarCategoriaGastoRequest request) =>
        Ok(await gastos.CrearCategoriaAsync(request));

    [HttpPut("categorias/{id:int}")]
    public async Task<ActionResult<CategoriaGastoDto>> EditarCategoria(int id, GuardarCategoriaGastoRequest request) =>
        Ok(await gastos.EditarCategoriaAsync(id, request));
}
