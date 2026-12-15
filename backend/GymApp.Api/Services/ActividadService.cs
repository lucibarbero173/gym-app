using GymApp.Api.Data;
using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GymApp.Api.Services;

/// <summary>Actividades del gimnasio. Solo existen en la versión con actividades.</summary>
public interface IActividadService
{
    Task<IReadOnlyList<ActividadDto>> ListarAsync(bool incluirInactivas);
    Task<ActividadDto> CrearAsync(GuardarActividadRequest request);
    Task<ActividadDto> EditarAsync(int id, GuardarActividadRequest request);
    Task<ActividadDto> CambiarActivaAsync(int id, bool activa);

    /// <summary>Si hay que mostrarle las rutinas a este socio o, sin socio, al personal.</summary>
    Task<bool> UsaRutinasAsync(int? socioId);
}

public class ActividadService(
    AppDbContext db,
    IHistorialService historial,
    IReloj reloj,
    IOptions<GimnasioOptions> gimnasio) : IActividadService
{
    private readonly bool _conActividades = gimnasio.Value.ConActividades;

    public async Task<IReadOnlyList<ActividadDto>> ListarAsync(bool incluirInactivas)
    {
        AsegurarVersion();
        return await db.Actividades.AsNoTracking()
            .Where(a => incluirInactivas || a.Activa)
            .OrderByDescending(a => a.Activa).ThenBy(a => a.Nombre)
            .Select(a => new ActividadDto(a.Id, a.Nombre, a.UsaRutinas, a.Activa))
            .ToListAsync();
    }

    public async Task<ActividadDto> CrearAsync(GuardarActividadRequest request)
    {
        AsegurarVersion();
        var nombre = request.Nombre.Trim();
        await ValidarNombreAsync(nombre, null);

        var actividad = new Actividad { Nombre = nombre, UsaRutinas = request.UsaRutinas, Activa = true };
        db.Actividades.Add(actividad);
        await db.SaveChangesAsync();
        historial.Registrar(nameof(Actividad), actividad.Id, "Alta", $"Alta de la actividad {Describir(actividad)}.");
        await db.SaveChangesAsync();
        return ADto(actividad);
    }

    public async Task<ActividadDto> EditarAsync(int id, GuardarActividadRequest request)
    {
        AsegurarVersion();
        var actividad = await BuscarAsync(id);
        var nombre = request.Nombre.Trim();
        await ValidarNombreAsync(nombre, id);

        var antes = Describir(actividad);
        actividad.Nombre = nombre;
        actividad.UsaRutinas = request.UsaRutinas;
        var despues = Describir(actividad);
        if (antes != despues) historial.Registrar(nameof(Actividad), id, "Edicion", $"Actividad {antes} → {despues}.");
        await db.SaveChangesAsync();
        return ADto(actividad);
    }

    public async Task<ActividadDto> CambiarActivaAsync(int id, bool activa)
    {
        AsegurarVersion();
        var actividad = await BuscarAsync(id);
        if (actividad.Activa == activa) return ADto(actividad);

        if (!activa)
        {
            var planes = await db.Planes.Where(p => p.Activo && p.Actividades.Any(a => a.ActividadId == id))
                .OrderBy(p => p.Nombre).Select(p => p.Nombre).ToListAsync();
            if (planes.Count > 0)
                throw new ReglaNegocioException($"{actividad.Nombre} está en planes activos ({string.Join(", ", planes)}). Primero cambiá o desactivá esos planes.");
        }

        actividad.Activa = activa;
        historial.Registrar(nameof(Actividad), id, activa ? "Reactivacion" : "Baja",
            $"Actividad '{actividad.Nombre}' {(activa ? "reactivada" : "dada de baja")}.");
        await db.SaveChangesAsync();
        return ADto(actividad);
    }

    public async Task<bool> UsaRutinasAsync(int? socioId)
    {
        if (!_conActividades) return true;

        if (socioId is not null)
        {
            // Si un profe ya le armó una rutina, la ve siempre.
            if (await db.Rutinas.AnyAsync(r => r.SocioId == socioId && r.Estado == EstadoRutina.Activa)) return true;

            // Manda la cuota en curso; si no tiene, la próxima o la última que tuvo.
            var hoy = reloj.Hoy;
            var cuota = await db.Membresias.AsNoTracking()
                .Where(m => m.SocioId == socioId && m.Estado == EstadoMembresia.Activa)
                .OrderBy(m => m.FechaInicio <= hoy && m.FechaVencimiento >= hoy ? 0 : 1)
                .ThenByDescending(m => m.FechaVencimiento)
                .Select(m => new { Tiene = m.Actividades.Any(), Usa = m.Actividades.Any(a => a.Actividad.UsaRutinas) })
                .FirstOrDefaultAsync();
            if (cuota is { Tiene: true }) return cuota.Usa;
        }

        // El gimnasio en general. Si todavía no cargó actividades, no se esconde nada.
        var usan = await db.Actividades.Where(a => a.Activa).Select(a => a.UsaRutinas).Distinct().ToListAsync();
        return usan.Count == 0 || usan.Contains(true);
    }

    private void AsegurarVersion()
    {
        if (!_conActividades) throw new NoEncontradoException("Este gimnasio no usa la versión con actividades.");
    }

    private async Task<Actividad> BuscarAsync(int id) =>
        await db.Actividades.FirstOrDefaultAsync(a => a.Id == id) ?? throw new NoEncontradoException("La actividad no existe.");

    private async Task ValidarNombreAsync(string nombre, int? idExcluido)
    {
        if (await db.Actividades.AnyAsync(a => a.Nombre.ToLower() == nombre.ToLower() && a.Id != idExcluido))
            throw new ReglaNegocioException($"Ya existe una actividad llamada '{nombre}'.");
    }

    private static string Describir(Actividad a) => $"'{a.Nombre}' ({(a.UsaRutinas ? "con" : "sin")} rutinas)";
    private static ActividadDto ADto(Actividad a) => new(a.Id, a.Nombre, a.UsaRutinas, a.Activa);
}
