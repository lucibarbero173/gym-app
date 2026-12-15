using System.ComponentModel.DataAnnotations;
using GymApp.Api.Models;

namespace GymApp.Api.DTOs;

/// <summary>Situación de una cuota, calculada a partir de las fechas y el estado.</summary>
public enum SituacionCuota
{
    Futura,
    Vigente,
    PorVencer,
    Vencida,
    Cancelada
}

public record MembresiaDto(
    int Id,
    int SocioId,
    string SocioNombre,
    string SocioDni,
    int PlanId,
    string PlanNombre,
    int? CantidadAccesos,
    DateOnly FechaInicio,
    DateOnly FechaVencimiento,
    decimal Precio,
    decimal Pagado,
    decimal PendienteDeConfirmar,
    decimal Saldo,
    EstadoMembresia Estado,
    SituacionCuota Situacion,
    int DiasRestantes,
    IReadOnlyList<ParteActividadDto> Actividades);

public record CrearMembresiaRequest(
    [Required(ErrorMessage = "Elegí un plan.")] int? PlanId,
    DateOnly? FechaInicio,
    [Range(0, 99_999_999, ErrorMessage = "El precio no puede ser negativo.")] decimal? Precio);

public enum FiltroCuotas
{
    Vencidas,
    PorVencer,
    ConDeuda
}
