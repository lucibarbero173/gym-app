using System.ComponentModel.DataAnnotations;
using GymApp.Api.Models;

namespace GymApp.Api.DTOs;

public record PagoDto(
    int Id,
    int MembresiaId,
    int SocioId,
    string SocioNombre,
    string PlanNombre,
    decimal Importe,
    DateTime Fecha,
    MedioPago MedioPago,
    EstadoPago Estado,
    string? Observaciones,
    string? MotivoAnulacion,
    string? RegistradoPor);

public record RegistrarPagoRequest(
    [Range(0.01, 99_999_999, ErrorMessage = "El importe debe ser mayor a 0.")] decimal Importe,
    [Required(ErrorMessage = "Elegí el medio de pago.")] MedioPago? MedioPago,
    // true si el pago queda pendiente de confirmar (por ejemplo, una transferencia sin acreditar).
    bool Pendiente,
    [MaxLength(500)] string? Observaciones);

public record AnularPagoRequest(
    [Required(ErrorMessage = "Indicá el motivo de la anulación."), MaxLength(500)] string Motivo);

public record ListadoPagosDto(IReadOnlyList<PagoDto> Items, decimal TotalCobrado, decimal TotalPendiente);
