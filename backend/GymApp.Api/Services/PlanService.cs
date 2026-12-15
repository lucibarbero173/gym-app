using GymApp.Api.Data;
using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GymApp.Api.Services;

public interface IPlanService
{
    Task<IReadOnlyList<PlanDto>> ListarAsync(bool incluirInactivos);
    Task<PlanDto> ObtenerAsync(int id);
    Task<PlanDto> CrearAsync(GuardarPlanRequest request);
    Task<PlanDto> EditarAsync(int id, GuardarPlanRequest request);
    Task<PlanDto> CambiarActivoAsync(int id, bool activo);
}

public class PlanService(AppDbContext db, IHistorialService historial, IOptions<GimnasioOptions> gimnasio) : IPlanService
{
    private static readonly System.Globalization.CultureInfo Ar = System.Globalization.CultureInfo.GetCultureInfo("es-AR");
    private readonly bool _conActividades = gimnasio.Value.ConActividades;

    public async Task<IReadOnlyList<PlanDto>> ListarAsync(bool incluirInactivos) =>
        await db.Planes.AsNoTracking()
            .Where(p => incluirInactivos || p.Activo)
            .OrderByDescending(p => p.Activo).ThenBy(p => p.Precio).ThenBy(p => p.Nombre)
            .Select(p => new PlanDto(p.Id, p.Nombre, p.Precio, p.DuracionDias, p.CantidadAccesos, p.Activo,
                p.Actividades.OrderByDescending(a => a.Importe).ThenBy(a => a.Actividad.Nombre)
                    .Select(a => new ParteActividadDto(a.ActividadId, a.Actividad.Nombre, a.Importe)).ToList()))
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
        await AplicarActividadesAsync(plan, request);
        db.Planes.Add(plan);
        await db.SaveChangesAsync();
        historial.Registrar(nameof(Plan), plan.Id, "Alta", $"Alta del plan '{plan.Nombre}': {Describir(plan)}.");
        await db.SaveChangesAsync();
        return ADto(plan);
    }

    public async Task<PlanDto> EditarAsync(int id, GuardarPlanRequest request)
    {
        var plan = await BuscarAsync(id);
        var nombre = request.Nombre.Trim();
        await ValidarNombreAsync(nombre, id);

        // Las membresías ya creadas guardan su propio precio y fechas: editar el plan no las modifica.
        var antes = $"'{plan.Nombre}': {Describir(plan)}";
        plan.Nombre = nombre;
        plan.Precio = request.Precio;
        plan.DuracionDias = request.DuracionDias;
        plan.CantidadAccesos = request.CantidadAccesos;
        var sinActividades = plan.Actividades.Count == 0;
        await AplicarActividadesAsync(plan, request);
        if (sinActividades && plan.Actividades.Count > 0) await CompletarCuotasAsync(plan);
        var despues = $"'{plan.Nombre}': {Describir(plan)}";
        if (antes != despues) historial.Registrar(nameof(Plan), plan.Id, "Edicion", $"Plan {antes} → {despues}.");
        await db.SaveChangesAsync();
        return ADto(plan);
    }

    public async Task<PlanDto> CambiarActivoAsync(int id, bool activo)
    {
        var plan = await BuscarAsync(id);
        if (plan.Activo == activo) return ADto(plan);
        plan.Activo = activo;
        historial.Registrar(nameof(Plan), plan.Id, activo ? "Reactivacion" : "Baja", $"Plan '{plan.Nombre}' {(activo ? "reactivado" : "dado de baja")}.");
        await db.SaveChangesAsync();
        return ADto(plan);
    }

    private async Task<Plan> BuscarAsync(int id) =>
        await db.Planes.Include(p => p.Actividades).ThenInclude(a => a.Actividad).FirstOrDefaultAsync(p => p.Id == id) ?? throw new NoEncontradoException("El plan no existe.");

    private async Task ValidarNombreAsync(string nombre, int? idExcluido)
    {
        if (await db.Planes.AnyAsync(p => p.Nombre.ToLower() == nombre.ToLower() && p.Id != idExcluido))
            throw new ReglaNegocioException($"Ya existe un plan llamado '{nombre}'.");
    }

    /// <summary>Guarda el reparto del precio entre las actividades del plan.</summary>
    private async Task AplicarActividadesAsync(Plan plan, GuardarPlanRequest request)
    {
        if (!_conActividades)
        {
            // Versión sin actividades: si el plan trae un reparto de antes, sigue al precio.
            var importes = RepartoActividades.Repartir(plan.Actividades.Select(a => a.Importe).ToList(), plan.Precio);
            for (var i = 0; i < importes.Count; i++) plan.Actividades[i].Importe = importes[i];
            return;
        }

        var partes = request.Actividades ?? [];
        if (partes.Count == 0) throw new ReglaNegocioException("Elegí la actividad del plan.");
        var ids = partes.Select(p => p.ActividadId!.Value).ToList();
        if (ids.Distinct().Count() != ids.Count) throw new ReglaNegocioException("Hay una actividad repetida en el plan.");
        if (partes.Any(p => p.Importe != Math.Round(p.Importe, 2))) throw new ReglaNegocioException("Los importes pueden tener hasta dos decimales.");
        var suma = partes.Sum(p => p.Importe);
        if (suma != plan.Precio)
            throw new ReglaNegocioException($"Las actividades suman {suma.ToString("C", Ar)} y el precio del plan es {plan.Precio.ToString("C", Ar)}.");

        var actividades = await db.Actividades.Where(a => ids.Contains(a.Id)).ToDictionaryAsync(a => a.Id);
        foreach (var id in ids)
        {
            if (!actividades.TryGetValue(id, out var actividad)) throw new NoEncontradoException("Una de las actividades no existe.");
            if (!actividad.Activa && plan.Actividades.All(a => a.ActividadId != id))
                throw new ReglaNegocioException($"La actividad {actividad.Nombre} está desactivada.");
        }

        plan.Actividades.RemoveAll(a => !ids.Contains(a.ActividadId));
        foreach (var parte in partes)
        {
            var actual = plan.Actividades.FirstOrDefault(a => a.ActividadId == parte.ActividadId);
            if (actual is null) plan.Actividades.Add(new PlanActividad { ActividadId = parte.ActividadId!.Value, Actividad = actividades[parte.ActividadId.Value], Importe = parte.Importe });
            else actual.Importe = parte.Importe;
        }
    }

    /// <summary>
    /// Un gimnasio que pasa a la versión con actividades ya tiene cuotas cargadas: al asignarle la actividad
    /// al plan, se completan las que no tienen ninguna, cada una según su propio precio.
    /// </summary>
    private async Task CompletarCuotasAsync(Plan plan)
    {
        var cuotas = await db.Membresias.Include(m => m.Actividades).Where(m => m.PlanId == plan.Id && !m.Actividades.Any()).ToListAsync();
        foreach (var cuota in cuotas) cuota.Actividades.AddRange(ParaCuota(plan, cuota.Precio));
    }

    /// <summary>El reparto del plan, ajustado al precio acordado para una cuota.</summary>
    internal static IEnumerable<MembresiaActividad> ParaCuota(Plan plan, decimal precio)
    {
        var importes = RepartoActividades.Repartir(plan.Actividades.Select(a => a.Importe).ToList(), precio);
        return plan.Actividades.Select((a, i) => new MembresiaActividad { ActividadId = a.ActividadId, Importe = importes[i] });
    }

    private static string Describir(Plan p) =>
        $"{p.Precio.ToString("C", Ar)}, {p.DuracionDias} días, " +
        (p.CantidadAccesos is null ? "accesos ilimitados" : $"{p.CantidadAccesos} accesos") +
        (p.Actividades.Count == 0 ? "" : $", {string.Join(" + ", Ordenadas(p).Select(a => $"{a.Actividad.Nombre} {a.Importe.ToString("C", Ar)}"))}");

    private static IEnumerable<PlanActividad> Ordenadas(Plan p) => p.Actividades.OrderByDescending(a => a.Importe).ThenBy(a => a.Actividad.Nombre);

    private static PlanDto ADto(Plan p) => new(p.Id, p.Nombre, p.Precio, p.DuracionDias, p.CantidadAccesos, p.Activo,
        Ordenadas(p).Select(a => new ParteActividadDto(a.ActividadId, a.Actividad.Nombre, a.Importe)).ToList());
}
