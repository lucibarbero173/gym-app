using GymApp.Api.Data;
using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services.Common;
using Microsoft.EntityFrameworkCore;

namespace GymApp.Api.Services;

/// <summary>
/// Registra cambios en el Historial. No guarda por sí solo: agrega el registro al DbContext
/// para que se persista en el mismo SaveChanges que el cambio (todo o nada).
/// </summary>
public interface IHistorialService
{
    /// <param name="usuarioId">Quién lo hizo, si no es el usuario autenticado (por ejemplo, en el login).</param>
    void Registrar(string entidad, object entidadId, string accion, string detalle, int? socioId = null, Guid? usuarioId = null);

    Task<PaginaDto<HistorialDto>> ListarAsync(FiltroHistorial filtro, int pagina, int tamanioPagina);

    /// <summary>Opciones para los filtros de la pantalla: el personal y las entidades registradas.</summary>
    Task<FiltrosHistorialDto> FiltrosAsync();
}

/// <param name="Desde">Día local inicial, inclusive.</param>
/// <param name="Hasta">Día local final, inclusive.</param>
public record FiltroHistorial(DateOnly? Desde, DateOnly? Hasta, int? SocioId, Guid? UsuarioId, string? Entidad, string? Texto);

public class HistorialService(AppDbContext db, IUsuarioActual usuarioActual, IReloj reloj) : IHistorialService
{
    public void Registrar(string entidad, object entidadId, string accion, string detalle, int? socioId = null, Guid? usuarioId = null)
    {
        db.Historial.Add(new Historial
        {
            Fecha = reloj.AhoraUtc,
            UsuarioId = usuarioId ?? usuarioActual.Id,
            SocioId = socioId,
            Entidad = entidad,
            EntidadId = entidadId.ToString() ?? string.Empty,
            Accion = accion,
            Detalle = detalle.Length > 2000 ? detalle[..2000] : detalle
        });
    }

    public async Task<PaginaDto<HistorialDto>> ListarAsync(FiltroHistorial filtro, int pagina, int tamanioPagina)
    {
        pagina = Math.Max(1, pagina);
        tamanioPagina = Math.Clamp(tamanioPagina, 1, 100);
        if (filtro.Desde is { } d && filtro.Hasta is { } h && d > h)
            throw new ReglaNegocioException("La fecha 'desde' no puede ser posterior a 'hasta'.");

        var query = db.Historial.AsNoTracking();
        if (filtro.Desde is { } desde)
        {
            var desdeUtc = reloj.InicioDelDiaUtc(desde);
            query = query.Where(x => x.Fecha >= desdeUtc);
        }
        if (filtro.Hasta is { } hasta)
        {
            var hastaUtc = reloj.InicioDelDiaUtc(hasta.AddDays(1));
            query = query.Where(x => x.Fecha < hastaUtc);
        }
        if (filtro.SocioId is { } socioId) query = query.Where(x => x.SocioId == socioId);
        if (filtro.UsuarioId is { } usuarioId) query = query.Where(x => x.UsuarioId == usuarioId);
        if (!string.IsNullOrWhiteSpace(filtro.Entidad)) query = query.Where(x => x.Entidad == filtro.Entidad);
        if (!string.IsNullOrWhiteSpace(filtro.Texto))
        {
            var patron = $"%{filtro.Texto.Trim()}%";
            query = query.Where(x => EF.Functions.ILike(EF.Functions.Unaccent(x.Detalle), EF.Functions.Unaccent(patron)));
        }

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(x => x.Fecha).ThenByDescending(x => x.Id)
            .Skip((pagina - 1) * tamanioPagina)
            .Take(tamanioPagina)
            .Select(x => new HistorialDto(
                x.Id, x.Fecha, x.UsuarioId,
                x.UsuarioId == null ? null
                    : db.Profesores.Where(p => p.UsuarioId == x.UsuarioId).Select(p => p.Nombre + " " + p.Apellido).FirstOrDefault()
                      ?? db.Socios.Where(s => s.UsuarioId == x.UsuarioId).Select(s => s.Nombre + " " + s.Apellido).FirstOrDefault()
                      ?? x.Usuario!.Email,
                x.SocioId,
                x.Socio == null ? null : x.Socio.Nombre + " " + x.Socio.Apellido,
                x.Entidad, x.EntidadId, x.Accion, x.Detalle))
            .ToListAsync();

        return new PaginaDto<HistorialDto>(items, total, pagina, tamanioPagina);
    }

    public async Task<FiltrosHistorialDto> FiltrosAsync()
    {
        // El personal: administradores y profesores (los socios se filtran por la ficha del socio).
        var personal = await (
            from ur in db.UserRoles
            join r in db.Roles on ur.RoleId equals r.Id
            join u in db.Users on ur.UserId equals u.Id
            where r.Name == Roles.Administrador || r.Name == Roles.Profesor
            select new
            {
                u.Id,
                Rol = r.Name!,
                Nombre = db.Profesores.Where(p => p.UsuarioId == u.Id).Select(p => p.Nombre + " " + p.Apellido).FirstOrDefault() ?? u.Email!
            }).ToListAsync();

        var entidades = await db.Historial.AsNoTracking().Select(x => x.Entidad).Distinct().OrderBy(x => x).ToListAsync();

        return new FiltrosHistorialDto(
            personal.OrderBy(p => p.Rol).ThenBy(p => p.Nombre).Select(p => new OpcionUsuarioDto(p.Id, p.Nombre, p.Rol)).ToList(),
            entidades);
    }
}
