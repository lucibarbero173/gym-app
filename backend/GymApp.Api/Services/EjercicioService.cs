using GymApp.Api.Data;
using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services.Common;
using Microsoft.EntityFrameworkCore;

namespace GymApp.Api.Services;

public interface IEjercicioService
{
    Task<IReadOnlyList<EjercicioDto>> ListarAsync(string? busqueda, GrupoMuscular? grupo, bool incluirInactivos);
    Task<EjercicioDto> CrearAsync(GuardarEjercicioRequest request);
    Task<EjercicioDto> EditarAsync(int id, GuardarEjercicioRequest request);
    Task<EjercicioDto> CambiarActivoAsync(int id, bool activo);
}

public class EjercicioService(AppDbContext db) : IEjercicioService
{
    public async Task<IReadOnlyList<EjercicioDto>> ListarAsync(string? busqueda, GrupoMuscular? grupo, bool incluirInactivos)
    {
        var query = db.Ejercicios.AsNoTracking();
        if (!incluirInactivos) query = query.Where(e => e.Activo);
        if (grupo is not null) query = query.Where(e => e.GrupoMuscular == grupo);
        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            var patron = $"%{busqueda.Trim()}%";
            query = query.Where(e => EF.Functions.ILike(EF.Functions.Unaccent(e.Nombre), EF.Functions.Unaccent(patron)));
        }
        return await query.OrderBy(e => e.Nombre).Select(e => ADto(e)).ToListAsync();
    }

    public async Task<EjercicioDto> CrearAsync(GuardarEjercicioRequest request)
    {
        var nombre = request.Nombre.Trim();
        await ValidarNombreAsync(nombre, null);
        var ejercicio = new Ejercicio
        {
            Nombre = nombre,
            GrupoMuscular = request.GrupoMuscular!.Value,
            Descripcion = Limpiar(request.Descripcion),
            VideoUrl = ValidarVideo(request.VideoUrl)
        };
        db.Ejercicios.Add(ejercicio);
        await db.SaveChangesAsync();
        return ADto(ejercicio);
    }

    public async Task<EjercicioDto> EditarAsync(int id, GuardarEjercicioRequest request)
    {
        var ejercicio = await db.Ejercicios.FindAsync(id) ?? throw new NoEncontradoException("El ejercicio no existe.");
        var nombre = request.Nombre.Trim();
        await ValidarNombreAsync(nombre, id);
        ejercicio.Nombre = nombre;
        ejercicio.GrupoMuscular = request.GrupoMuscular!.Value;
        ejercicio.Descripcion = Limpiar(request.Descripcion);
        ejercicio.VideoUrl = ValidarVideo(request.VideoUrl);
        await db.SaveChangesAsync();
        return ADto(ejercicio);
    }

    /// <summary>Desactivar lo saca de la biblioteca para rutinas nuevas; las rutinas que ya lo usan no cambian.</summary>
    public async Task<EjercicioDto> CambiarActivoAsync(int id, bool activo)
    {
        var ejercicio = await db.Ejercicios.FindAsync(id) ?? throw new NoEncontradoException("El ejercicio no existe.");
        ejercicio.Activo = activo;
        await db.SaveChangesAsync();
        return ADto(ejercicio);
    }

    private async Task ValidarNombreAsync(string nombre, int? idExcluido)
    {
        var normal = nombre.ToLower();
        if (await db.Ejercicios.AnyAsync(e => e.Nombre.ToLower() == normal && e.Id != idExcluido))
            throw new ReglaNegocioException($"Ya existe un ejercicio llamado \"{nombre}\".");
    }

    private static string? ValidarVideo(string? url)
    {
        url = Limpiar(url);
        if (url is null) return null;
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
            throw new ReglaNegocioException("El link del video tiene que empezar con https://");
        return url;
    }

    private static string? Limpiar(string? valor) => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();

    private static EjercicioDto ADto(Ejercicio e) => new(e.Id, e.Nombre, e.GrupoMuscular, e.Descripcion, e.VideoUrl, e.Activo);
}
