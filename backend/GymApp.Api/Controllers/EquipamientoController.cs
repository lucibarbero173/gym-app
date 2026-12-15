using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymApp.Api.Controllers;

/// <summary>Equipamiento: lo administra el admin; los profesores ven el estado de los equipos y reportan fallas.</summary>
[ApiController]
[Route("api/equipamiento")]
[Authorize]
public class EquipamientoController(IEquipamientoService equipamiento) : ControllerBase
{
    private const string Personal = $"{Roles.Administrador},{Roles.Profesor}";

    // ---------- Personal (admin y profesores) ----------

    [HttpGet("sala"), Authorize(Roles = Personal)]
    public async Task<ActionResult<IReadOnlyList<EquipoSalaDto>>> Sala() => Ok(await equipamiento.SalaAsync());

    [HttpGet("{id:int}/foto"), Authorize(Roles = Personal)]
    public async Task<IActionResult> Foto(int id) => this.Devolver(await equipamiento.AbrirFotoAsync(id));

    [HttpPost("{id:int}/fallas"), Authorize(Roles = Personal)]
    public async Task<ActionResult<FallaReportadaDto>> Reportar(int id, ReportarFallaRequest request) =>
        Ok(await equipamiento.ReportarFallaAsync(id, request));

    [HttpPost("fallas/{id:int}/foto"), Authorize(Roles = Personal)]
    [RequestSizeLimit(ArchivoPrivado.LimitePedido)]
    [RequestFormLimits(MultipartBodyLengthLimit = ArchivoPrivado.LimitePedido)]
    public async Task<IActionResult> SubirFotoFalla(int id, [FromForm] SubirFotoEquipoForm form)
    {
        await equipamiento.SubirFotoFallaAsync(id, form.Archivo.AEntrada());
        return NoContent();
    }

    // ---------- Administración ----------

    [HttpGet, Authorize(Roles = Roles.Administrador)]
    public async Task<ActionResult<IReadOnlyList<EquipoDto>>> Listar([FromQuery] bool incluirBajas = false) =>
        Ok(await equipamiento.ListarAsync(incluirBajas));

    [HttpGet("resumen"), Authorize(Roles = Roles.Administrador)]
    public async Task<ActionResult<ResumenEquipamientoDto>> Resumen() => Ok(await equipamiento.ResumenAsync());

    [HttpGet("{id:int}"), Authorize(Roles = Roles.Administrador)]
    public async Task<ActionResult<EquipoDetalleDto>> Obtener(int id) => Ok(await equipamiento.ObtenerAsync(id));

    [HttpPost, Authorize(Roles = Roles.Administrador)]
    public async Task<ActionResult<EquipoDetalleDto>> Crear(CrearEquipoRequest request)
    {
        var detalle = await equipamiento.CrearAsync(request);
        return CreatedAtAction(nameof(Obtener), new { id = detalle.Equipo.Id }, detalle);
    }

    [HttpPut("{id:int}"), Authorize(Roles = Roles.Administrador)]
    public async Task<ActionResult<EquipoDetalleDto>> Editar(int id, GuardarEquipoRequest request) =>
        Ok(await equipamiento.EditarAsync(id, request));

    [HttpPut("{id:int}/baja"), Authorize(Roles = Roles.Administrador)]
    public async Task<ActionResult<EquipoDetalleDto>> DarDeBaja(int id, BajaEquipoRequest request) =>
        Ok(await equipamiento.DarDeBajaAsync(id, request.Motivo));

    [HttpPut("{id:int}/reactivar"), Authorize(Roles = Roles.Administrador)]
    public async Task<ActionResult<EquipoDetalleDto>> Reactivar(int id) => Ok(await equipamiento.ReactivarAsync(id));

    [HttpPost("{id:int}/foto"), Authorize(Roles = Roles.Administrador)]
    [RequestSizeLimit(ArchivoPrivado.LimitePedido)]
    [RequestFormLimits(MultipartBodyLengthLimit = ArchivoPrivado.LimitePedido)]
    public async Task<IActionResult> SubirFoto(int id, [FromForm] SubirFotoEquipoForm form)
    {
        await equipamiento.SubirFotoAsync(id, form.Archivo.AEntrada());
        return NoContent();
    }

    /// <summary>Las fallas abiertas o, con abiertas=false, las últimas resueltas.</summary>
    [HttpGet("fallas"), Authorize(Roles = Roles.Administrador)]
    public async Task<ActionResult<IReadOnlyList<FallaDto>>> Fallas([FromQuery] bool abiertas = true) =>
        Ok(await equipamiento.FallasAsync(abiertas));

    [HttpGet("fallas/{id:int}/foto"), Authorize(Roles = Roles.Administrador)]
    public async Task<IActionResult> FotoFalla(int id) => this.Devolver(await equipamiento.AbrirFotoFallaAsync(id));

    [HttpPut("fallas/{id:int}/reparacion"), Authorize(Roles = Roles.Administrador)]
    public async Task<ActionResult<FallaDto>> IniciarReparacion(int id, IniciarReparacionRequest request) =>
        Ok(await equipamiento.IniciarReparacionAsync(id, request.Tecnico));

    [HttpPut("fallas/{id:int}/resolver"), Authorize(Roles = Roles.Administrador)]
    public async Task<ActionResult<FallaDto>> Resolver(int id, ResolverFallaRequest request) =>
        Ok(await equipamiento.ResolverFallaAsync(id, request));

    [HttpGet("tareas"), Authorize(Roles = Roles.Administrador)]
    public async Task<ActionResult<IReadOnlyList<TareaMantenimientoDto>>> Tareas() => Ok(await equipamiento.TareasAsync());

    [HttpPost("{id:int}/tareas"), Authorize(Roles = Roles.Administrador)]
    public async Task<ActionResult<TareaMantenimientoDto>> CrearTarea(int id, GuardarTareaRequest request) =>
        Ok(await equipamiento.CrearTareaAsync(id, request));

    [HttpPut("tareas/{id:int}"), Authorize(Roles = Roles.Administrador)]
    public async Task<ActionResult<TareaMantenimientoDto>> EditarTarea(int id, GuardarTareaRequest request) =>
        Ok(await equipamiento.EditarTareaAsync(id, request));

    [HttpPost("tareas/{id:int}/realizado"), Authorize(Roles = Roles.Administrador)]
    public async Task<ActionResult<TareaMantenimientoDto>> Realizado(int id, RegistrarMantenimientoRequest request) =>
        Ok(await equipamiento.RegistrarMantenimientoAsync(id, request));
}
