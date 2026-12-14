using Microsoft.AspNetCore.Identity;

namespace GymApp.Api.Models;

/// <summary>
/// Usuario de Identity. El email es también el nombre de usuario para el login.
/// Los datos personales viven en la entidad de cada rol (Socio o Profesor).
/// </summary>
public class ApplicationUser : IdentityUser<Guid>
{
    public Socio? Socio { get; set; }
    public Profesor? Profesor { get; set; }
}
