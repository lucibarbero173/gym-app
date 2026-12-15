using System.ComponentModel.DataAnnotations;

namespace GymApp.Api.DTOs;

public record LoginRequest(
    [Required(ErrorMessage = "Ingresá tu email."), EmailAddress(ErrorMessage = "El email no es válido.")] string Email,
    [Required(ErrorMessage = "Ingresá tu contraseña.")] string Password);

/// <param name="ConActividades">El gimnasio usa la versión con actividades.</param>
/// <param name="UsaRutinas">Si corresponde mostrarle las rutinas: al socio, según su plan; al personal, según las actividades del gimnasio.</param>
public record UsuarioDto(
    Guid Id, string Email, string Nombre, string Rol, int? SocioId, bool EmailConfirmado, bool ConActividades, bool UsaRutinas);

public record LoginResponse(string Token, DateTime ExpiraUtc, UsuarioDto Usuario);

public record CambiarPasswordRequest(
    [Required(ErrorMessage = "Ingresá tu contraseña actual.")] string PasswordActual,
    [Required(ErrorMessage = "Ingresá la contraseña nueva.")] string PasswordNueva);

public record ConfirmarEmailRequest(
    [Required] Guid UsuarioId,
    [Required(ErrorMessage = "Falta el token.")] string Token);

public record OlvidePasswordRequest(
    [Required(ErrorMessage = "Ingresá tu email."), EmailAddress(ErrorMessage = "El email no es válido.")] string Email);

public record RestablecerPasswordRequest(
    [Required, EmailAddress(ErrorMessage = "El email no es válido.")] string Email,
    [Required(ErrorMessage = "Falta el token.")] string Token,
    [Required(ErrorMessage = "Ingresá la contraseña nueva.")] string PasswordNueva);
