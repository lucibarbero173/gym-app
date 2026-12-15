using System.ComponentModel.DataAnnotations;
using GymApp.Api.Models;

namespace GymApp.Api.DTOs;

/// <param name="CompraEnGastos">La compra quedó cargada en Gastos.</param>
public record EquipoDto(
    int Id,
    string Nombre,
    CategoriaEquipo Categoria,
    string? Marca,
    string? Modelo,
    string? NumeroSerie,
    int Cantidad,
    DateOnly? FechaCompra,
    decimal? PrecioCompra,
    DateOnly? GarantiaHasta,
    string? Notas,
    bool TieneFoto,
    bool CompraEnGastos,
    EstadoEquipo Estado,
    int FallasAbiertas,
    DateOnly? FechaBaja,
    string? MotivoBaja,
    DateOnly? UltimoMantenimiento,
    DateOnly? ProximoMantenimiento);

/// <param name="GastoTotal">Reparaciones y mantenimientos (sin la compra ni los gastos anulados).</param>
/// <param name="DiasParado">Días con una falla grave abierta (los que se superponen cuentan una vez).</param>
public record EquipoDetalleDto(
    EquipoDto Equipo,
    decimal GastoTotal,
    int DiasParado,
    IReadOnlyList<FallaDto> Fallas,
    IReadOnlyList<TareaMantenimientoDto> Tareas,
    IReadOnlyList<MantenimientoDto> Mantenimientos);

public record GuardarEquipoRequest(
    [Required(ErrorMessage = "Poné un nombre."), MaxLength(100, ErrorMessage = "El nombre puede tener hasta 100 caracteres.")] string Nombre,
    [Required(ErrorMessage = "Elegí la categoría.")] CategoriaEquipo? Categoria,
    [MaxLength(60)] string? Marca,
    [MaxLength(60)] string? Modelo,
    [MaxLength(60)] string? NumeroSerie,
    [Range(1, 1000, ErrorMessage = "La cantidad debe estar entre 1 y 1000.")] int Cantidad,
    DateOnly? FechaCompra,
    [Range(0, 999_999_999, ErrorMessage = "El precio no puede ser negativo.")] decimal? PrecioCompra,
    DateOnly? GarantiaHasta,
    [MaxLength(500)] string? Notas);

/// <param name="CargarEnGastos">Carga la compra en Gastos (categoría Equipamiento). Apagado por defecto.</param>
public record CrearEquipoRequest(
    [Required] GuardarEquipoRequest Equipo,
    bool CargarEnGastos = false,
    MedioPago? MedioPago = null);

public record BajaEquipoRequest(
    [Required(ErrorMessage = "Indicá el motivo de la baja."), MaxLength(300)] string Motivo);

// ---------- Fallas ----------

public record FallaDto(
    int Id,
    int EquipoId,
    string Equipo,
    string Descripcion,
    GravedadFalla Gravedad,
    EstadoFalla Estado,
    bool TieneFoto,
    DateTime FechaReporte,
    string? ReportadoPor,
    DateOnly? FechaReparacion,
    string? Tecnico,
    DateOnly? FechaResolucion,
    string? Trabajo,
    decimal? Costo,
    bool EnGastos);

public record ReportarFallaRequest(
    [Required(ErrorMessage = "Contá qué le pasa."), MaxLength(500, ErrorMessage = "La descripción puede tener hasta 500 caracteres.")] string Descripcion,
    [Required(ErrorMessage = "Indicá si se puede usar o no.")] GravedadFalla? Gravedad);

public record FallaReportadaDto(int Id);

public record IniciarReparacionRequest([MaxLength(120)] string? Tecnico);

/// <param name="CargarEnGastos">Carga el costo en Gastos (categoría Mantenimiento). Prendido por defecto.</param>
public record ResolverFallaRequest(
    [Required(ErrorMessage = "Indicá la fecha.")] DateOnly? Fecha,
    [Required(ErrorMessage = "Contá qué se hizo."), MaxLength(500)] string Trabajo,
    [MaxLength(120)] string? Tecnico,
    [Range(0, 999_999_999, ErrorMessage = "El costo no puede ser negativo.")] decimal? Costo,
    bool CargarEnGastos = true,
    MedioPago? MedioPago = null);

// ---------- Mantenimiento preventivo ----------

/// <param name="DiasRestantes">Negativo si está vencida.</param>
public record TareaMantenimientoDto(int Id, int EquipoId, string Equipo, string Nombre, int CadaDias, DateOnly? Ultima, DateOnly Proxima, int DiasRestantes, bool Activa);

public record GuardarTareaRequest(
    [Required(ErrorMessage = "Poné un nombre a la tarea."), MaxLength(100)] string Nombre,
    [Range(1, 3650, ErrorMessage = "La frecuencia debe estar entre 1 y 3650 días.")] int CadaDias,
    [Required(ErrorMessage = "Indicá la próxima fecha.")] DateOnly? Proxima,
    bool Activa = true);

public record MantenimientoDto(int Id, int TareaId, string Tarea, DateOnly Fecha, string? Tecnico, string? Notas, decimal? Costo, bool EnGastos, string? RegistradoPor);

/// <param name="CargarEnGastos">Carga el costo en Gastos (categoría Mantenimiento). Prendido por defecto.</param>
public record RegistrarMantenimientoRequest(
    [Required(ErrorMessage = "Indicá la fecha.")] DateOnly? Fecha,
    [MaxLength(120)] string? Tecnico,
    [MaxLength(500)] string? Notas,
    [Range(0, 999_999_999, ErrorMessage = "El costo no puede ser negativo.")] decimal? Costo,
    bool CargarEnGastos = true,
    MedioPago? MedioPago = null);

// ---------- Resumen y vista de la sala ----------

public record ResumenEquipamientoDto(int FueraDeServicio, int ConFalla, int MantenimientosVencidos, int MantenimientosProximos);

/// <summary>Lo que ve un profesor: estado y fallas abiertas, sin precios ni costos.</summary>
public record EquipoSalaDto(int Id, string Nombre, CategoriaEquipo Categoria, string? Marca, string? Modelo, int Cantidad, EstadoEquipo Estado,
    bool TieneFoto, IReadOnlyList<FallaSalaDto> Fallas);

public record FallaSalaDto(int Id, string Descripcion, GravedadFalla Gravedad, EstadoFalla Estado, DateTime FechaReporte);

public class SubirFotoEquipoForm
{
    [Required(ErrorMessage = "Elegí la foto.")] public IFormFile Archivo { get; set; } = null!;
}
