using GymApp.Api.Models;

namespace GymApp.Api.DTOs;

public record NotificacionDto(long Id, TipoNotificacion Tipo, string Titulo, string Mensaje, string? Link, DateTime Fecha, bool Leida);

public record CantidadNotificacionesDto(int SinLeer);

public record HistorialDto(
    long Id,
    DateTime Fecha,
    Guid? UsuarioId,
    /// <summary>Quién lo hizo. Null = el sistema.</summary>
    string? Usuario,
    int? SocioId,
    string? Socio,
    string Entidad,
    string EntidadId,
    string Accion,
    string Detalle);

public record OpcionUsuarioDto(Guid Id, string Nombre, string Rol);

public record FiltrosHistorialDto(IReadOnlyList<OpcionUsuarioDto> Usuarios, IReadOnlyList<string> Entidades);

public record EjecucionAlertasDto(int Id, DateOnly Dia, DateTime Inicio, DateTime? Fin, bool Manual, int Generadas, string? Error);
