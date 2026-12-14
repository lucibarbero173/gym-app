using GymApp.Api.DTOs;
using GymApp.Api.Services;
using GymApp.Api.Services.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace GymApp.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(IAuthService auth, IUsuarioActual usuarioActual) : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request) =>
        Ok(await auth.LoginAsync(request));

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<UsuarioDto>> Me() =>
        Ok(await auth.ObtenerUsuarioAsync(usuarioActual.IdRequerido));

    [HttpPost("cambiar-password")]
    [Authorize]
    public async Task<IActionResult> CambiarPassword(CambiarPasswordRequest request)
    {
        await auth.CambiarPasswordAsync(usuarioActual.IdRequerido, request);
        return NoContent();
    }

    [HttpPost("confirmar-email")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> ConfirmarEmail(ConfirmarEmailRequest request)
    {
        await auth.ConfirmarEmailAsync(request);
        return NoContent();
    }

    [HttpPost("olvide-password")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> OlvidePassword(OlvidePasswordRequest request)
    {
        await auth.OlvidePasswordAsync(request);
        return NoContent();
    }

    [HttpPost("restablecer-password")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> RestablecerPassword(RestablecerPasswordRequest request)
    {
        await auth.RestablecerPasswordAsync(request);
        return NoContent();
    }
}
