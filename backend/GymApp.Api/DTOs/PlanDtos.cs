using System.ComponentModel.DataAnnotations;

namespace GymApp.Api.DTOs;

public record PlanDto(int Id, string Nombre, decimal Precio, int DuracionDias, int? CantidadAccesos, bool Activo, IReadOnlyList<ParteActividadDto> Actividades);

/// <param name="Actividades">Solo en la versión con actividades: una (individual) o varias (combinado), que suman el precio.</param>
public record GuardarPlanRequest(
    [Required(ErrorMessage = "El nombre es obligatorio."), MaxLength(100)] string Nombre,
    [Range(0, 99_999_999, ErrorMessage = "El precio no puede ser negativo.")] decimal Precio,
    [Range(1, 3650, ErrorMessage = "La duración debe ser de 1 a 3650 días.")] int DuracionDias,
    [Range(1, 10_000, ErrorMessage = "La cantidad de accesos debe ser mayor a 0 (dejala vacía para ilimitado).")] int? CantidadAccesos,
    IReadOnlyList<GuardarParteActividad>? Actividades = null);

public record CambiarActivoRequest(bool Activo);
