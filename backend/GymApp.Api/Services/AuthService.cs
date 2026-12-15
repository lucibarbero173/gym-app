using GymApp.Api.Data;
using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services.Common;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GymApp.Api.Services;

public interface IAuthService
{
    Task<LoginResponse> LoginAsync(LoginRequest request);
    Task<UsuarioDto> ObtenerUsuarioAsync(Guid usuarioId);
    Task CambiarPasswordAsync(Guid usuarioId, CambiarPasswordRequest request);
    Task ConfirmarEmailAsync(ConfirmarEmailRequest request);
    Task ReenviarConfirmacionAsync(Guid usuarioId);
    Task OlvidePasswordAsync(OlvidePasswordRequest request);
    Task RestablecerPasswordAsync(RestablecerPasswordRequest request);
}

public class AuthService(
    AppDbContext db,
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    ITokenService tokenService,
    IEmailCuentaService emailCuenta,
    IHistorialService historial,
    IActividadService actividades,
    IOptions<GimnasioOptions> gimnasio,
    ILogger<AuthService> logger) : IAuthService
{
    private const string CredencialesInvalidas = "Email o contraseña incorrectos.";

    public async Task<LoginResponse> LoginAsync(LoginRequest request)
    {
        var usuario = await userManager.FindByEmailAsync(request.Email.Trim())
            ?? throw new ReglaNegocioException(CredencialesInvalidas);

        var resultado = await signInManager.CheckPasswordSignInAsync(usuario, request.Password, lockoutOnFailure: true);
        if (resultado.IsLockedOut)
            throw new ReglaNegocioException("Demasiados intentos fallidos. Probá de nuevo en unos minutos.");
        if (!resultado.Succeeded)
            throw new ReglaNegocioException(CredencialesInvalidas);

        var dto = await ArmarUsuarioDtoAsync(usuario);
        if (dto.Rol == Roles.Profesor && await db.Profesores.AnyAsync(p => p.UsuarioId == usuario.Id && !p.Activo))
            throw new ReglaNegocioException("Tu usuario de profesor está dado de baja. Consultá con la administración.");
        // Actividad del personal: queda en el historial (los socios entran demasiado seguido para registrarlo).
        if (dto.Rol is Roles.Administrador or Roles.Profesor)
        {
            historial.Registrar("Usuario", usuario.Id, "Ingreso", $"{(dto.Nombre == dto.Rol ? usuario.Email : dto.Nombre)} ({dto.Rol}) inició sesión.", usuarioId: usuario.Id);
            await db.SaveChangesAsync();
        }

        var (token, expira) = tokenService.Generar(dto.Id, dto.Email, dto.Nombre, dto.Rol, dto.SocioId);
        return new LoginResponse(token, expira, dto);
    }

    public async Task<UsuarioDto> ObtenerUsuarioAsync(Guid usuarioId)
    {
        var usuario = await userManager.FindByIdAsync(usuarioId.ToString())
            ?? throw new NoEncontradoException("Usuario no encontrado.");
        return await ArmarUsuarioDtoAsync(usuario);
    }

    public async Task CambiarPasswordAsync(Guid usuarioId, CambiarPasswordRequest request)
    {
        var usuario = await userManager.FindByIdAsync(usuarioId.ToString())
            ?? throw new NoEncontradoException("Usuario no encontrado.");
        (await userManager.ChangePasswordAsync(usuario, request.PasswordActual, request.PasswordNueva)).AsegurarExito();
    }

    public async Task ConfirmarEmailAsync(ConfirmarEmailRequest request)
    {
        var usuario = await userManager.FindByIdAsync(request.UsuarioId.ToString())
            ?? throw new ReglaNegocioException("El link no es válido o ya venció. Pedí uno nuevo.");
        if (usuario.EmailConfirmed) return;

        var token = emailCuenta.DecodificarToken(request.Token);
        (await userManager.ConfirmEmailAsync(usuario, token)).AsegurarExito();
    }

    public async Task ReenviarConfirmacionAsync(Guid usuarioId)
    {
        var usuario = await userManager.FindByIdAsync(usuarioId.ToString())
            ?? throw new NoEncontradoException("Usuario no encontrado.");
        if (usuario.EmailConfirmed)
            throw new ReglaNegocioException("El email ya está confirmado.");

        var nombre = await NombreAsync(usuario);
        if (!await emailCuenta.EnviarConfirmacionAsync(usuario, nombre))
            throw new ReglaNegocioException("No se pudo enviar el email. Probá de nuevo más tarde.");
    }

    public async Task OlvidePasswordAsync(OlvidePasswordRequest request)
    {
        // Siempre responde OK, exista o no el email, para no revelar quién está registrado.
        var usuario = await userManager.FindByEmailAsync(request.Email.Trim());
        if (usuario is null)
        {
            logger.LogInformation("Pedido de restablecer contraseña para un email inexistente.");
            return;
        }
        await emailCuenta.EnviarRestablecerPasswordAsync(usuario);
    }

    public async Task RestablecerPasswordAsync(RestablecerPasswordRequest request)
    {
        var usuario = await userManager.FindByEmailAsync(request.Email.Trim())
            ?? throw new ReglaNegocioException("El link no es válido o ya venció. Pedí uno nuevo.");

        var token = emailCuenta.DecodificarToken(request.Token);
        (await userManager.ResetPasswordAsync(usuario, token, request.PasswordNueva)).AsegurarExito();

        // Si recibió el link en su casilla, el email es suyo: lo damos por confirmado.
        if (!usuario.EmailConfirmed)
        {
            usuario.EmailConfirmed = true;
            await userManager.UpdateAsync(usuario);
        }
        await userManager.ResetAccessFailedCountAsync(usuario);
        await userManager.SetLockoutEndDateAsync(usuario, null);
    }

    private async Task<UsuarioDto> ArmarUsuarioDtoAsync(ApplicationUser usuario)
    {
        var roles = await userManager.GetRolesAsync(usuario);
        var rol = Roles.Todos.FirstOrDefault(roles.Contains)
            ?? throw new SinPermisoException("El usuario no tiene un rol asignado.");

        var socio = await db.Socios.AsNoTracking()
            .Where(s => s.UsuarioId == usuario.Id)
            .Select(s => new { s.Id, s.Nombre, s.Apellido })
            .FirstOrDefaultAsync();

        var profesor = socio is null
            ? await db.Profesores.AsNoTracking().Where(p => p.UsuarioId == usuario.Id).Select(p => p.Nombre + " " + p.Apellido).FirstOrDefaultAsync()
            : null;
        var nombre = socio is not null ? $"{socio.Nombre} {socio.Apellido}" : profesor ?? rol;
        return new UsuarioDto(usuario.Id, usuario.Email!, nombre, rol, socio?.Id, usuario.EmailConfirmed,
            gimnasio.Value.ConActividades, await actividades.UsaRutinasAsync(socio?.Id));
    }

    private async Task<string> NombreAsync(ApplicationUser usuario) =>
        await db.Socios.Where(s => s.UsuarioId == usuario.Id).Select(s => s.Nombre).FirstOrDefaultAsync()
        ?? await db.Profesores.Where(p => p.UsuarioId == usuario.Id).Select(p => p.Nombre).FirstOrDefaultAsync()
        ?? usuario.Email!;
}
