using Microsoft.AspNetCore.Identity;

namespace GymApp.Api.Models;

/// <summary>
/// Usuario de Identity. El email es también el nombre de usuario para el login.
/// Los datos personales viven en la entidad de cada rol (Socio; Profesor en la Fase 3).
/// </summary>
public class ApplicationUser : IdentityUser<Guid>
{
    public Socio? Socio { get; set; }
}
