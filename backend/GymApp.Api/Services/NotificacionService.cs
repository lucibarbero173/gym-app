using GymApp.Api.Data;
using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services.Common;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GymApp.Api.Services;

/// <summary>Aviso a generar. La clave evita repetirlo: si ya existe para ese usuario, no se crea de nuevo.</summary>
public record NuevaNotificacion(
    Guid UsuarioId,
    TipoNotificacion Tipo,
    string Titulo,
    string Mensaje,
    string? Link,
    string Clave,
    int? SocioId = null);

/// <summary>Notificaciones internas (la campanita). Cada usuario ve solo las suyas.</summary>
public interface INotificacionService
{
    Task<PaginaDto<NotificacionDto>> ListarMiasAsync(int pagina, int tamanio, bool soloSinLeer);
    Task<int> SinLeerAsync();
    Task MarcarLeidaAsync(long id);
    Task LeerTodasAsync();

    /// <summary>Agrega al contexto las que todavía no existen (no guarda). Devuelve cuántas agregó.</summary>
    Task<int> AgregarAsync(IReadOnlyCollection<NuevaNotificacion> nuevas);

    /// <summary>Marca como leídas, para todos sus destinatarios, las notificaciones con esta clave.</summary>
    Task ResolverAsync(string clave);

    Task<IReadOnlyList<Guid>> AdministradoresAsync();
}

public class NotificacionService(
    AppDbContext db,
    UserManager<ApplicationUser> userManager,
    IUsuarioActual usuarioActual,
    IReloj reloj) : INotificacionService
{
    public async Task<PaginaDto<NotificacionDto>> ListarMiasAsync(int pagina, int tamanio, bool soloSinLeer)
    {
        var usuarioId = usuarioActual.IdRequerido;
        pagina = Math.Max(1, pagina);
        tamanio = Math.Clamp(tamanio, 1, 50);

        var query = db.Notificaciones.AsNoTracking().Where(n => n.UsuarioId == usuarioId);
        if (soloSinLeer) query = query.Where(n => n.FechaLeida == null);

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(n => n.Fecha).ThenByDescending(n => n.Id)
            .Skip((pagina - 1) * tamanio).Take(tamanio)
            .Select(n => new NotificacionDto(n.Id, n.Tipo, n.Titulo, n.Mensaje, n.Link, n.Fecha, n.FechaLeida != null))
            .ToListAsync();
        return new PaginaDto<NotificacionDto>(items, total, pagina, tamanio);
    }

    public async Task<int> SinLeerAsync()
    {
        var usuarioId = usuarioActual.IdRequerido;
        return await db.Notificaciones.CountAsync(n => n.UsuarioId == usuarioId && n.FechaLeida == null);
    }

    public async Task MarcarLeidaAsync(long id)
    {
        var usuarioId = usuarioActual.IdRequerido;
        var ahora = reloj.AhoraUtc;
        // Filtrar por usuario: nadie puede tocar las notificaciones de otro (para él "no existen").
        var existe = await db.Notificaciones.AnyAsync(n => n.Id == id && n.UsuarioId == usuarioId);
        if (!existe) throw new NoEncontradoException("La notificación no existe.");
        await db.Notificaciones.Where(n => n.Id == id && n.UsuarioId == usuarioId && n.FechaLeida == null)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.FechaLeida, ahora));
    }

    public async Task LeerTodasAsync()
    {
        var usuarioId = usuarioActual.IdRequerido;
        var ahora = reloj.AhoraUtc;
        await db.Notificaciones.Where(n => n.UsuarioId == usuarioId && n.FechaLeida == null)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.FechaLeida, ahora));
    }

    /// <summary>Devuelve cuántas se agregaron o actualizaron (no guarda: se persiste con el SaveChanges de quien llama).</summary>
    public async Task<int> AgregarAsync(IReadOnlyCollection<NuevaNotificacion> nuevas)
    {
        if (nuevas.Count == 0) return 0;

        var claves = nuevas.Select(n => n.Clave).Distinct().ToList();
        var existentes = (await db.Notificaciones.AsNoTracking()
                .Where(n => claves.Contains(n.Clave))
                .Select(n => new { n.UsuarioId, n.Clave })
                .ToListAsync())
            .Select(e => (e.UsuarioId, e.Clave))
            .ToHashSet();

        var ahora = reloj.AhoraUtc;
        var agregadas = 0;

        // Los resúmenes del día se reescriben con los datos de la última corrida:
        // si cambió algo, vuelven a quedar sin leer.
        var resumenes = nuevas.Where(n => n.Tipo == TipoNotificacion.Resumen && existentes.Contains((n.UsuarioId, n.Clave))).ToList();
        if (resumenes.Count > 0)
        {
            var clavesResumen = resumenes.Select(n => n.Clave).Distinct().ToList();
            var guardados = await db.Notificaciones.Where(n => clavesResumen.Contains(n.Clave)).ToListAsync();
            foreach (var n in resumenes)
            {
                var guardado = guardados.FirstOrDefault(g => g.UsuarioId == n.UsuarioId && g.Clave == n.Clave);
                var titulo = Cortar(n.Titulo, 150);
                var mensaje = Cortar(n.Mensaje, 1000);
                if (guardado is null || (guardado.Titulo == titulo && guardado.Mensaje == mensaje)) continue;
                guardado.Titulo = titulo;
                guardado.Mensaje = mensaje;
                guardado.Fecha = ahora;
                guardado.FechaLeida = null;
                agregadas++;
            }
        }

        foreach (var n in nuevas)
        {
            if (!existentes.Add((n.UsuarioId, n.Clave))) continue; // ya existía (o vino repetida)
            db.Notificaciones.Add(new Notificacion
            {
                UsuarioId = n.UsuarioId,
                Tipo = n.Tipo,
                Titulo = Cortar(n.Titulo, 150),
                Mensaje = Cortar(n.Mensaje, 1000),
                Link = n.Link,
                Clave = n.Clave,
                SocioId = n.SocioId,
                Fecha = ahora
            });
            agregadas++;
        }
        return agregadas;
    }

    public async Task ResolverAsync(string clave)
    {
        var ahora = reloj.AhoraUtc;
        await db.Notificaciones.Where(n => n.Clave == clave && n.FechaLeida == null)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.FechaLeida, ahora));
    }

    public async Task<IReadOnlyList<Guid>> AdministradoresAsync() =>
        (await userManager.GetUsersInRoleAsync(Roles.Administrador)).Select(u => u.Id).ToList();

    private static string Cortar(string texto, int maximo) => texto.Length <= maximo ? texto : texto[..(maximo - 1)] + "…";
}
