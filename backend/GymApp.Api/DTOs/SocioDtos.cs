using System.ComponentModel.DataAnnotations;
using GymApp.Api.Models;

namespace GymApp.Api.DTOs;

public record ContactoEmergenciaDto(
    [MaxLength(150)] string? Nombre,
    [MaxLength(30)] string? Telefono,
    [MaxLength(50)] string? Vinculo);

public record SocioListadoDto(
    int Id,
    string Nombre,
    string Apellido,
    string Dni,
    string Email,
    string? Telefono,
    EstadoSocio Estado,
    bool EmailConfirmado,
    DateOnly? VencimientoCuota,
    SituacionCuota? SituacionCuota,
    bool TieneDeuda,
    /// <summary>Inicio de la cuota que se muestra (para las que todavía no empezaron).</summary>
    DateOnly? InicioCuota = null);

public record SocioDetalleDto(
    int Id,
    string Nombre,
    string Apellido,
    string Dni,
    string Email,
    bool EmailConfirmado,
    string? Telefono,
    DateOnly? FechaNacimiento,
    EstadoSocio Estado,
    DateTime FechaInscripcion,
    ContactoEmergenciaDto ContactoEmergencia,
    DateOnly? AptoFisicoVencimiento);

public record CrearSocioRequest(
    [Required(ErrorMessage = "El nombre es obligatorio."), MaxLength(100)] string Nombre,
    [Required(ErrorMessage = "El apellido es obligatorio."), MaxLength(100)] string Apellido,
    [Required(ErrorMessage = "El DNI es obligatorio."), RegularExpression(@"^\d{6,10}$", ErrorMessage = "El DNI debe tener solo números (6 a 10 dígitos).")] string Dni,
    [Required(ErrorMessage = "El email es obligatorio."), EmailAddress(ErrorMessage = "El email no es válido."), MaxLength(256)] string Email,
    [MaxLength(30)] string? Telefono,
    DateOnly? FechaNacimiento,
    ContactoEmergenciaDto? ContactoEmergencia,
    [Required(ErrorMessage = "La contraseña inicial es obligatoria.")] string Password);

public record EditarSocioRequest(
    [Required(ErrorMessage = "El nombre es obligatorio."), MaxLength(100)] string Nombre,
    [Required(ErrorMessage = "El apellido es obligatorio."), MaxLength(100)] string Apellido,
    [Required(ErrorMessage = "El DNI es obligatorio."), RegularExpression(@"^\d{6,10}$", ErrorMessage = "El DNI debe tener solo números (6 a 10 dígitos).")] string Dni,
    [Required(ErrorMessage = "El email es obligatorio."), EmailAddress(ErrorMessage = "El email no es válido."), MaxLength(256)] string Email,
    [MaxLength(30)] string? Telefono,
    DateOnly? FechaNacimiento,
    ContactoEmergenciaDto? ContactoEmergencia);

public record CambiarEstadoSocioRequest(
    [Required(ErrorMessage = "Indicá el estado.")] EstadoSocio? Estado,
    [MaxLength(500)] string? Motivo);

/// <summary>Lo que el socio puede editar de sus propios datos.</summary>
public record EditarMiPerfilRequest(
    [MaxLength(30)] string? Telefono,
    ContactoEmergenciaDto? ContactoEmergencia);
