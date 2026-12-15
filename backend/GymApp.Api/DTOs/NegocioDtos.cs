using System.ComponentModel.DataAnnotations;
using GymApp.Api.Models;

namespace GymApp.Api.DTOs;

// ---------- Gastos ----------

public record CategoriaGastoDto(int Id, string Nombre, bool Activa, int CantidadGastos);

public record GuardarCategoriaGastoRequest(
    [Required(ErrorMessage = "Poné un nombre a la categoría."), MaxLength(60, ErrorMessage = "El nombre puede tener hasta 60 caracteres.")] string Nombre,
    bool Activa = true);

public record GastoDto(
    int Id,
    DateOnly Fecha,
    int CategoriaId,
    string Categoria,
    string Descripcion,
    decimal Importe,
    MedioPago MedioPago,
    string? Proveedor,
    bool EsFijo,
    bool TieneComprobante,
    bool ComprobanteEsPdf,
    EstadoGasto Estado,
    string? MotivoAnulacion,
    string? RegistradoPor,
    DateTime FechaRegistro);

public record GuardarGastoRequest(
    [Required(ErrorMessage = "Indicá la fecha.")] DateOnly? Fecha,
    [Required(ErrorMessage = "Elegí la categoría.")] int? CategoriaId,
    [Required(ErrorMessage = "Poné una descripción."), MaxLength(200, ErrorMessage = "La descripción puede tener hasta 200 caracteres.")] string Descripcion,
    [Range(0.01, 999_999_999, ErrorMessage = "El importe debe ser mayor a 0.")] decimal Importe,
    [Required(ErrorMessage = "Elegí el medio de pago.")] MedioPago? MedioPago,
    [MaxLength(120)] string? Proveedor,
    bool EsFijo);

public record AnularGastoRequest(
    [Required(ErrorMessage = "Indicá el motivo de la anulación."), MaxLength(300)] string Motivo);

/// <param name="Total">Suma de los registrados (sin anulados) con los filtros aplicados.</param>
public record ListadoGastosDto(IReadOnlyList<GastoDto> Items, decimal Total, IReadOnlyList<TotalCategoriaDto> PorCategoria);

public record TotalCategoriaDto(int CategoriaId, string Categoria, decimal Total);

/// <summary>Un gasto fijo del mes anterior que todavía no se cargó en el mes pedido.</summary>
public record GastoFijoPropuestoDto(int OrigenId, int CategoriaId, string Categoria, string Descripcion, decimal ImporteAnterior,
    DateOnly FechaAnterior, DateOnly FechaPropuesta, MedioPago MedioPago, string? Proveedor);

public record CargarGastosFijosRequest(
    [Required(ErrorMessage = "Elegí al menos un gasto.")] IReadOnlyList<GastoFijoACargar> Gastos);

public record GastoFijoACargar(
    [Required] int? OrigenId,
    [Required(ErrorMessage = "Indicá la fecha.")] DateOnly? Fecha,
    [Range(0.01, 999_999_999, ErrorMessage = "El importe debe ser mayor a 0.")] decimal Importe);

public class SubirComprobanteForm
{
    [Required(ErrorMessage = "Elegí el archivo.")] public IFormFile Archivo { get; set; } = null!;
}

// ---------- Riesgo de abandono ----------

public enum NivelRiesgo
{
    Bajo,
    Medio,
    Alto
}

public record RiesgoSocioDto(
    int SocioId,
    string Nombre,
    int Puntaje,
    NivelRiesgo Nivel,
    IReadOnlyList<string> Motivos,
    DateOnly? UltimaVisita,
    double VisitasSemanaActual,
    double VisitasSemanaAnterior,
    DateOnly? RiesgoAltoDesde);

// ---------- Gym Intelligence ----------

/// <param name="Mes">yyyy-MM.</param>
/// <param name="EsMesActual">Si es el mes en curso: los números son "hasta hoy" y hay proyección.</param>
public record IntelligenceDto(
    string Mes,
    bool EsMesActual,
    SociosMesDto Socios,
    FinanzasMesDto Finanzas,
    UsoMesDto Uso,
    IReadOnlyList<ProfesorAlumnosDto> Profesores,
    RiesgoResumenDto Riesgo,
    /// <summary>Null en la versión sin actividades.</summary>
    IReadOnlyList<ActividadMesDto>? Actividades);

/// <param name="Actividad">"Sin actividad" junta las cuotas de planes que todavía no tienen una.</param>
/// <param name="Socios">Con una cuota vigente algún día del mes. El que tiene un combinado cuenta en cada actividad.</param>
/// <param name="Ingresos">Lo cobrado en el mes, repartido según la parte de cada actividad en la cuota.</param>
public record ActividadMesDto(int? ActividadId, string Actividad, int Socios, decimal Ingresos);

/// <param name="PorcentajeRenovacion">Renovadas / (renovadas + no renovadas) de las cuotas que vencieron en el mes. Null si no venció ninguna con plazo cumplido.</param>
/// <param name="RenovacionEnPlazo">Vencieron en el mes y todavía están dentro de los días para renovar.</param>
/// <param name="Activos">Con una cuota vigente algún día del mes.</param>
/// <param name="Inactivos">Inscriptos hasta fin de mes sin cuota vigente en el mes.</param>
public record SociosMesDto(
    int Activos,
    int Inactivos,
    int Nuevos,
    int Bajas,
    IReadOnlyList<SocioBreveDto> DetalleBajas,
    int Renovadas,
    int NoRenovadas,
    int RenovacionEnPlazo,
    double? PorcentajeRenovacion);

public record SocioBreveDto(int Id, string Nombre, string Detalle);

/// <param name="Proyeccion">Solo en el mes actual: cobrado + saldo de las cuotas del mes + renovaciones esperadas.</param>
public record FinanzasMesDto(
    decimal Ingresos,
    decimal Gastos,
    decimal Resultado,
    double? Margen,
    IReadOnlyList<TotalCategoriaDto> GastosPorCategoria,
    ProyeccionDto? Proyeccion);

public record ProyeccionDto(decimal Total, decimal Cobrado, decimal SaldoCuotasDelMes, decimal RenovacionesEsperadas, int CuotasPorRenovar, double TasaRenovacionUsada);

/// <param name="Regulares">Socios con cuota vigente que vinieron al menos N veces por semana (promedio de 4 semanas).</param>
public record UsoMesDto(int SociosConCuota, int Regulares, double? PorcentajeRegulares, int Visitas, IReadOnlyList<FranjaConcurridaDto> HorariosPico);

public record FranjaConcurridaDto(DiaSemana Dia, int Hora, int Visitas);

public record ProfesorAlumnosDto(int ProfesorId, string Nombre, int Alumnos);

public record RiesgoResumenDto(int Alto, int Medio, IReadOnlyList<RiesgoSocioDto> Principales);

/// <summary>Un mes de la serie: plata y movimiento de socios.</summary>
public record IntelligenceMesDto(string Mes, decimal Ingresos, decimal Gastos, decimal Resultado, int Nuevos, int Bajas, int Activos);
