using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymApp.Api.Controllers;

/// <summary>El kiosco pregunta quién es (para validar el código de vinculación y mostrar su nombre).</summary>
[ApiController]
[Route("api/kiosco")]
[Authorize(AuthenticationSchemes = DispositivoAuthHandler.Esquema, Roles = Roles.Dispositivo)]
public class KioscoController : ControllerBase
{
    [HttpGet("yo")]
    public ActionResult<KioscoDto> Yo() => Ok(new KioscoDto(User.FindFirst("name")?.Value ?? "Lector"));
}
