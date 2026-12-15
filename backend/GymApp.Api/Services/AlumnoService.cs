using GymApp.Api.Data;
using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GymApp.Api.Services;

/// <summary>
/// Los socios vistos por un profesor: sin datos sensibles (pagos, salud).
/// Sus alumnos son los socios a los que les armó una rutina; para armar una nueva puede buscar cualquier socio activo.
/// </summary>
public interface IAlumnoService
{
    Task<IReadOnlyList<AlumnoListadoDto>> ListarAsync(string? busqueda, bool todos);
    Task<AlumnoDto> ObtenerAsync(int socioId);
    Task<ResumenProfesorDto> ResumenAsync();

    /// <summary>Racha y medallas del alumno (sin puntos ni canjes), con el mismo permiso que su ficha.</summary>
    Task<GamificacionSocioDto> LogrosAsync(int socioId);
}

public class AlumnoService(
    AppDbContext db,
    IProfesorService profesores,
    IEntrenamientoService entrenamiento,
    IUsuarioActual usuarioActual,
    IReloj reloj,
    IOptions<AlertasOptions> alertas,
    IGamificacionService gamificacion) : IAlumnoService
{
    /// <summary>Días sin venir a partir de los cuales el profesor ve al alumno en "hace mucho que no viene" (el mismo umbral que la alerta).</summary>
    private readonly int DiasSinVenir = alertas.Value.DiasSinVenir;

    private bool EsAdmin => usuarioActual.EsRol(Roles.Administrador);

    /// <summary>El profesor logueado; null si es el administrador.</summary>
    private async Task<int?> ProfesorIdAsync() => EsAdmin ? null : await profesores.IdActualAsync();

    public async Task<IReadOnlyList<AlumnoListadoDto>> ListarAsync(string? busqueda, bool todos)
    {
        var profesorId = await ProfesorIdAsync();
        var query = db.Socios.AsNoTracking();

        if (todos)
            query = query.Where(s => s.Estado == EstadoSocio.Activo);
        else if (profesorId is not null)
            query = query.Where(s => db.Rutinas.Any(r => r.SocioId == s.Id && r.ProfesorId == profesorId));
        else
            query = query.Where(s => db.Rutinas.Any(r => r.SocioId == s.Id));

        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            var patron = $"%{busqueda.Trim()}%";
            query = query.Where(s =>
                EF.Functions.ILike(EF.Functions.Unaccent(s.Nombre + " " + s.Apellido), EF.Functions.Unaccent(patron)) ||
                EF.Functions.ILike(EF.Functions.Unaccent(s.Apellido + " " + s.Nombre), EF.Functions.Unaccent(patron)) ||
                EF.Functions.ILike(s.Dni, patron));
        }
        else if (todos)
        {
            return []; // para buscar entre todos los socios hay que escribir algo
        }

        var filas = await query
            .OrderBy(s => s.Apellido).ThenBy(s => s.Nombre)
            .Take(todos ? 20 : 300)
            .Select(s => new
            {
                s.Id, s.Nombre, s.Apellido, s.Estado,
                EsMio = profesorId != null && db.Rutinas.Any(r => r.SocioId == s.Id && r.ProfesorId == profesorId),
                Activa = db.Rutinas.Where(r => r.SocioId == s.Id && r.Estado == EstadoRutina.Activa)
                    .Select(r => new { r.Nombre, Profesor = r.Profesor.Nombre + " " + r.Profesor.Apellido }).FirstOrDefault(),
                UltimaVisita = db.Asistencias.Where(a => a.SocioId == s.Id).Max(a => (DateTime?)a.FechaEntrada),
                UltimaSesion = db.SesionesEntrenamiento.Where(x => x.SocioId == s.Id).Max(x => (DateOnly?)x.Fecha)
            })
            .ToListAsync();

        return filas.Select(f => new AlumnoListadoDto(
            f.Id, f.Nombre, f.Apellido, f.Estado, f.EsMio, f.Activa?.Nombre, f.Activa?.Profesor, f.UltimaVisita, f.UltimaSesion)).ToList();
    }

    public async Task<GamificacionSocioDto> LogrosAsync(int socioId)
    {
        var profesorId = await ProfesorIdAsync();
        var estado = await db.Socios.AsNoTracking().Where(s => s.Id == socioId).Select(s => (EstadoSocio?)s.Estado).FirstOrDefaultAsync()
            ?? throw new NoEncontradoException("El socio no existe.");
        await VerificarAccesoAsync(profesorId, socioId, estado);
        return await gamificacion.DeSocioAsync(socioId, incluirPuntos: false);
    }

    /// <summary>El profesor ve a sus alumnos (cualquier rutina suya) y a los socios activos.</summary>
    private async Task<bool> VerificarAccesoAsync(int? profesorId, int socioId, EstadoSocio estado)
    {
        var esMio = profesorId is not null && await db.Rutinas.AnyAsync(r => r.SocioId == socioId && r.ProfesorId == profesorId);
        if (profesorId is not null && !esMio && estado != EstadoSocio.Activo)
            throw new SinPermisoException("Solo podés ver a tus alumnos o a socios activos.");
        return esMio;
    }

    public async Task<AlumnoDto> ObtenerAsync(int socioId)
    {
        var profesorId = await ProfesorIdAsync();
        var socio = await db.Socios.AsNoTracking().Include(s => s.Usuario).FirstOrDefaultAsync(s => s.Id == socioId)
            ?? throw new NoEncontradoException("El socio no existe.");

        var esMio = await VerificarAccesoAsync(profesorId, socioId, socio.Estado);

        var hoy = reloj.Hoy;
        var inicioMes = reloj.InicioDelDiaUtc(new DateOnly(hoy.Year, hoy.Month, 1));
        var visitas = await db.Asistencias.AsNoTracking().Where(a => a.SocioId == socioId)
            .GroupBy(a => 1)
            .Select(g => new
            {
                DelMes = g.Count(a => a.FechaEntrada >= inicioMes),
                Ultima = g.Max(a => (DateTime?)a.FechaEntrada),
                Adentro = g.Any(a => a.FechaSalida == null)
            })
            .FirstOrDefaultAsync();

        var rutinas = await db.Rutinas.AsNoTracking().Where(r => r.SocioId == socioId)
            .OrderBy(r => r.Estado == EstadoRutina.Activa ? 0 : r.Estado == EstadoRutina.Borrador ? 1 : 2)
            .ThenByDescending(r => r.FechaModificacion)
            .Select(r => new RutinaListadoDto(r.Id, r.Nombre, r.SocioId, r.Socio.Nombre + " " + r.Socio.Apellido, r.ProfesorId,
                r.Profesor.Nombre + " " + r.Profesor.Apellido, r.Objetivo, r.Estado, r.FechaInicio, r.FechaFin, r.Dias.Count, r.FechaModificacion))
            .ToListAsync();

        var sugerencias = (await entrenamiento.SugerenciasAsync([socioId])).GetValueOrDefault(socioId, [])
            .Where(s => !s.ProfesorYaIndicoMas).ToList();
        var puedeActualizarPesos = profesorId is null || rutinas.Any(r => r.Estado == EstadoRutina.Activa && r.ProfesorId == profesorId);
        var c = socio.ContactoEmergencia;

        return new AlumnoDto(
            socio.Id, socio.Nombre, socio.Apellido, Edad(socio.FechaNacimiento, hoy), socio.Usuario.Email!, socio.Telefono,
            new ContactoEmergenciaDto(c.Nombre, c.Telefono, c.Vinculo), socio.Estado, esMio,
            visitas?.Adentro ?? false, visitas?.DelMes ?? 0, visitas?.Ultima,
            rutinas, await entrenamiento.ListarSesionesAsync(socioId, 10), sugerencias,
            esMio && socio.CompartirFotosConProfesores,
            puedeActualizarPesos);
    }

    public async Task<ResumenProfesorDto> ResumenAsync()
    {
        var profesorId = await profesores.IdActualAsync();
        var profesor = await profesores.ObtenerAsync(profesorId);
        var hoy = reloj.Hoy;
        var inicioHoy = reloj.InicioDelDiaUtc(hoy);

        // Alumnos: socios con una rutina activa de este profesor.
        var alumnos = await db.Rutinas.AsNoTracking()
            .Where(r => r.ProfesorId == profesorId && r.Estado == EstadoRutina.Activa)
            .Select(r => new { r.SocioId, Nombre = r.Socio.Nombre + " " + r.Socio.Apellido })
            .Distinct()
            .ToListAsync();
        var ids = alumnos.Select(a => a.SocioId).ToList();
        var nombre = alumnos.ToDictionary(a => a.SocioId, a => a.Nombre);

        var adentro = await db.Asistencias.AsNoTracking()
            .Where(a => ids.Contains(a.SocioId) && a.FechaSalida == null)
            .Select(a => new { a.SocioId, a.FechaEntrada })
            .ToListAsync();

        var sesionesHoy = await db.SesionesEntrenamiento.AsNoTracking()
            .Where(s => ids.Contains(s.SocioId) && s.Fecha == hoy)
            .OrderByDescending(s => s.FechaRegistro)
            .Select(s => new SesionAlumnoDto(s.Id, s.SocioId, s.Socio.Nombre + " " + s.Socio.Apellido, s.NombreDia, s.FechaRegistro))
            .ToListAsync();

        var ultimas = await db.Asistencias.AsNoTracking()
            .Where(a => ids.Contains(a.SocioId))
            .GroupBy(a => a.SocioId)
            .Select(g => new { SocioId = g.Key, Ultima = g.Max(a => a.FechaEntrada) })
            .ToDictionaryAsync(x => x.SocioId, x => x.Ultima);
        var limite = inicioHoy.AddDays(-DiasSinVenir);
        var sinVenir = ids
            .Where(id => !ultimas.TryGetValue(id, out var u) || u < limite)
            .Select(id => new AlumnoBreveDto(id, nombre[id],
                ultimas.TryGetValue(id, out var u) ? $"Última visita: {reloj.ALocal(u):dd/MM}" : "Nunca vino"))
            .OrderBy(a => a.Nombre)
            .ToList();

        var sugerencias = await entrenamiento.SugerenciasAsync(ids);
        var paraSubir = sugerencias
            .SelectMany(kv => kv.Value.Where(s => !s.ProfesorYaIndicoMas).Select(s => new SugerenciaAlumnoDto(kv.Key, nombre[kv.Key], s)))
            .OrderBy(s => s.Socio)
            .ToList();

        var borradores = await db.Rutinas.AsNoTracking()
            .Where(r => r.ProfesorId == profesorId && r.Estado == EstadoRutina.Borrador)
            .OrderByDescending(r => r.FechaModificacion)
            .Select(r => new RutinaListadoDto(r.Id, r.Nombre, r.SocioId, r.Socio.Nombre + " " + r.Socio.Apellido, r.ProfesorId,
                r.Profesor.Nombre + " " + r.Profesor.Apellido, r.Objetivo, r.Estado, r.FechaInicio, r.FechaFin, r.Dias.Count, r.FechaModificacion))
            .ToListAsync();

        return new ResumenProfesorDto(
            profesor.Nombre,
            ids.Count,
            adentro.OrderBy(a => a.FechaEntrada)
                .Select(a => new AlumnoBreveDto(a.SocioId, nombre[a.SocioId], $"Entró {reloj.ALocal(a.FechaEntrada):HH:mm}"))
                .ToList(),
            sesionesHoy,
            paraSubir,
            sinVenir,
            borradores,
            profesor.Horarios.Select(h => new FranjaHorarioDto(profesorId, profesor.Nombre, h.Dia!.Value, h.Desde!.Value, h.Hasta!.Value, h.Actividad)).ToList(),
            DiasSinVenir);
    }

    private static int? Edad(DateOnly? nacimiento, DateOnly hoy)
    {
        if (nacimiento is not { } n) return null;
        var edad = hoy.Year - n.Year;
        if (hoy < n.AddYears(edad)) edad--;
        return edad;
    }
}
