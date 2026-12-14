using GymApp.Api.Data;
using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services.Common;
using Microsoft.EntityFrameworkCore;

namespace GymApp.Api.Services;

public interface IPlanService
{
    Task<IReadOnlyList<PlanDto>> ListarAsync(bool incluirInactivos);
    Task<PlanDto> ObtenerAsync(int id);
    Task<PlanDto> CrearAsync(GuardarPlanRequest request);
    Task<PlanDto> EditarAsync(int id, GuardarPlanRequest request);
    Task<PlanDto> CambiarActivoAsync(int id, bool activo);
}

public class PlanService(AppDbContext db) : IPlanService
{
    public async Task<IReadOnlyList<PlanDto>> ListarAsync(bool incluirInactivos) =>
        await db.Planes.AsNoTracking()
            .Where(p => incluirInactivos || p.Activo)
            .OrderByDescending(p => p.Activo).ThenBy(p => p.Precio).ThenBy(p => p.Nombre)
            .Select(p => new PlanDto(p.Id, p.Nombre, p.Precio, p.DuracionDias, p.CantidadAccesos, p.Activo))
            .ToListAsync();

    public async Task<PlanDto> ObtenerAsync(int id) => ADto(await BuscarAsync(id));

    public async Task<PlanDto> CrearAsync(GuardarPlanRequest request)
    {
        var nombre = request.Nombre.Trim();
        await ValidarNombreAsync(nombre, null);

        var plan = new Plan
        {
            Nombre = nombre,
            Precio = request.Precio,
            DuracionDias = request.DuracionDias,
            CantidadAccesos = request.CantidadAccesos,
            Activo = true
        };
        db.Planes.Add(plan);
        await db.SaveChangesAsync();
        return ADto(plan);
    }

    public async Task<PlanDto> EditarAsync(int id, GuardarPlanRequest request)
    {
        var plan = await BuscarAsync(id);
        var nombre = request.Nombre.Trim();
        await ValidarNombreAsync(nombre, id);

        // Las membresías ya creadas guardan su propio precio y fechas: editar el plan no las modifica.
        plan.Nombre = nombre;
        plan.Precio = request.Precio;
        plan.DuracionDias = request.DuracionDias;
        plan.CantidadAccesos = request.CantidadAccesos;
        await db.SaveChangesAsync();
        return ADto(plan);
    }

    public async Task<PlanDto> CambiarActivoAsync(int id, bool activo)
    {
        var plan = await BuscarAsync(id);
        plan.Activo = activo;
        await db.SaveChangesAsync();
        return ADto(plan);
    }

    private async Task<Plan> BuscarAsync(int id) =>
        await db.Planes.FirstOrDefaultAsync(p => p.Id == id) ?? throw new NoEncontradoException("El plan no existe.");

    private async Task ValidarNombreAsync(string nombre, int? idExcluido)
    {
        if (await db.Planes.AnyAsync(p => p.Nombre.ToLower() == nombre.ToLower() && p.Id != idExcluido))
            throw new ReglaNegocioException($"Ya existe un plan llamado '{nombre}'.");
    }

    private static PlanDto ADto(Plan p) => new(p.Id, p.Nombre, p.Precio, p.DuracionDias, p.CantidadAccesos, p.Activo);
}
