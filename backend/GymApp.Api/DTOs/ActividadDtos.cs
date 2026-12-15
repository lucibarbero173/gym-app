using System.ComponentModel.DataAnnotations;

namespace GymApp.Api.DTOs;

public record ActividadDto(int Id, string Nombre, bool UsaRutinas, bool Activa);

public record GuardarActividadRequest(
    [Required(ErrorMessage = "El nombre es obligatorio."), MaxLength(60, ErrorMessage = "El nombre puede tener hasta 60 letras.")] string Nombre,
    bool UsaRutinas);

/// <summary>Una actividad de un plan o de una cuota, con la parte del precio que le toca.</summary>
public record ParteActividadDto(int ActividadId, string Nombre, decimal Importe);

public record GuardarParteActividad(
    [Required(ErrorMessage = "Elegí la actividad.")] int? ActividadId,
    [Range(0, 99_999_999, ErrorMessage = "El importe no puede ser negativo.")] decimal Importe);
