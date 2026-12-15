using System.Globalization;
using GymApp.Api.Data;
using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GymApp.Api.Services;

public interface IMembresiaService
{
    Task<IReadOnlyList<MembresiaDto>> ListarDeSocioAsync(int socioId);
    Task<MembresiaDto> ObtenerAsync(int id);
    Task<MembresiaDto> CrearAsync(int socioId, CrearMembresiaRequest request);
    Task<MembresiaDto> CancelarAsync(int id);
    Task<IReadOnlyList<MembresiaDto>> ListarCuotasAsync(FiltroCuotas filtro);
    Task<int> ContarCuotasAsync(FiltroCuotas filtro);
}

public class MembresiaService(
    AppDbContext db,
    IHistorialService historial,
    IReloj reloj,
    IOptions<GimnasioOptions> gimnasio) : IMembresiaService
{
    private static readonly CultureInfo Ar = CultureInfo.GetCultureInfo("es-AR");
    private readonly int _diasAviso = gimnasio.Value.DiasAvisoVencimiento;

    public async Task<IReadOnlyList<MembresiaDto>> ListarDeSocioAsync(int socioId)
    {
        if (!await db.Socios.AnyAsync(s => s.Id == socioId))
            throw new NoEncontradoException("El socio no existe.");

        return await ProyectarAsync(db.Membresias
            .Where(m => m.SocioId == socioId)
            .OrderByDescending(m => m.FechaInicio).ThenByDescending(m => m.Id));
    }

    public async Task<MembresiaDto> ObtenerAsync(int id) =>
        (await ProyectarAsync(db.Membresias.Where(m => m.Id == id))).FirstOrDefault()
        ?? throw new NoEncontradoException("La membresía no existe.");

    public async Task<MembresiaDto> CrearAsync(int socioId, CrearMembresiaRequest request)
    {
        var socio = await db.Socios.FirstOrDefaultAsync(s => s.Id == socioId)
            ?? throw new NoEncontradoException("El socio no existe.");
        if (socio.Estado == EstadoSocio.Inactivo)
            throw new ReglaNegocioException("El socio está inactivo. Reactivalo antes de asignarle un plan.");

        var plan = await db.Planes.Include(p => p.Actividades).FirstOrDefaultAsync(p => p.Id == request.PlanId)
            ?? throw new NoEncontradoException("El plan no existe.");
        if (!plan.Activo)
            throw new ReglaNegocioException("El plan está desactivado.");

        var hoy = reloj.Hoy;
        var anterior = await db.Membresias
            .Where(m => m.SocioId == socioId && m.Estado == EstadoMembresia.Activa)
            .OrderByDescending(m => m.FechaVencimiento)
            .Select(m => new { m.FechaVencimiento, PlanNombre = m.Plan.Nombre, m.PlanId })
            .FirstOrDefaultAsync();

        // Renovación: empieza el día siguiente al vencimiento de la anterior, o hoy si ya venció.
        var inicio = request.FechaInicio
            ?? (anterior is not null && anterior.FechaVencimiento >= hoy ? anterior.FechaVencimiento.AddDays(1) : hoy);
        var vencimiento = CuotaCalculo.Vencimiento(inicio, plan.DuracionDias);

        var superpuesta = await db.Membresias
            .Where(m => m.SocioId == socioId && m.Estado == EstadoMembresia.Activa
                        && m.FechaInicio <= vencimiento && m.FechaVencimiento >= inicio)
            .Select(m => new { m.FechaInicio, m.FechaVencimiento })
            .FirstOrDefaultAsync();
        if (superpuesta is not null)
            throw new ReglaNegocioException(
                $"Las fechas se superponen con otra membresía del socio ({F(superpuesta.FechaInicio)} al {F(superpuesta.FechaVencimiento)}).");

        var membresia = new Membresia
        {
            SocioId = socioId,
            PlanId = plan.Id,
            FechaInicio = inicio,
            FechaVencimiento = vencimiento,
            Precio = request.Precio ?? plan.Precio,
            Estado = EstadoMembresia.Activa,
            FechaCreacion = reloj.AhoraUtc
        };
        membresia.Actividades.AddRange(PlanService.ParaCuota(plan, membresia.Precio));
        db.Membresias.Add(membresia);
        await db.SaveChangesAsync();

        var detalle = $"Plan {plan.Nombre} del {F(inicio)} al {F(vencimiento)}, precio {M(membresia.Precio)}";
        if (membresia.Precio != plan.Precio) detalle += $" (precio de lista {M(plan.Precio)})";
        detalle += ".";
        var accion = "Alta";
        if (anterior is not null)
        {
            accion = anterior.PlanId == plan.Id ? "Renovacion" : "CambioPlan";
            if (anterior.PlanId != plan.Id) detalle = $"Cambio de plan: {anterior.PlanNombre} → {plan.Nombre}. " + detalle;
        }
        historial.Registrar(nameof(Membresia), membresia.Id, accion, detalle, socioId);
        await db.SaveChangesAsync();

        return await ObtenerAsync(membresia.Id);
    }

    public async Task<MembresiaDto> CancelarAsync(int id)
    {
        var membresia = await db.Membresias.Include(m => m.Plan).FirstOrDefaultAsync(m => m.Id == id)
            ?? throw new NoEncontradoException("La membresía no existe.");
        if (membresia.Estado == EstadoMembresia.Cancelada)
            throw new ReglaNegocioException("La membresía ya está cancelada.");
        if (await db.Pagos.AnyAsync(p => p.MembresiaId == id && p.Estado != EstadoPago.Anulado))
            throw new ReglaNegocioException("La membresía tiene pagos registrados. Anulalos antes de cancelarla.");

        membresia.Estado = EstadoMembresia.Cancelada;
        historial.Registrar(nameof(Membresia), membresia.Id, "Cancelacion",
            $"Cancelada la membresía {membresia.Plan.Nombre} del {F(membresia.FechaInicio)} al {F(membresia.FechaVencimiento)}.",
            membresia.SocioId);
        await db.SaveChangesAsync();

        return await ObtenerAsync(id);
    }

    public async Task<IReadOnlyList<MembresiaDto>> ListarCuotasAsync(FiltroCuotas filtro)
    {
        var query = QueryCuotas(filtro);
        query = filtro == FiltroCuotas.Vencidas
            ? query.OrderByDescending(m => m.FechaVencimiento)
            : query.OrderBy(m => m.FechaVencimiento);
        return await ProyectarAsync(query.Take(500));
    }

    public Task<int> ContarCuotasAsync(FiltroCuotas filtro) =>
        filtro == FiltroCuotas.ConDeuda
            ? QueryCuotas(filtro).Select(m => m.SocioId).Distinct().CountAsync()
            : QueryCuotas(filtro).CountAsync();

    /// <summary>
    /// Vencidas / Por vencer: solo la última membresía de cada socio (si ya renovó, no aparece), socios no inactivos.
    /// Con deuda: membresías activas ya empezadas cuyo precio supera lo pagado.
    /// </summary>
    private IQueryable<Membresia> QueryCuotas(FiltroCuotas filtro)
    {
        var hoy = reloj.Hoy;
        var limite = hoy.AddDays(_diasAviso);
        var activas = db.Membresias.Where(m => m.Estado == EstadoMembresia.Activa);

        IQueryable<Membresia> ultimas = activas.Where(m =>
            m.Socio.Estado != EstadoSocio.Inactivo &&
            !db.Membresias.Any(o => o.SocioId == m.SocioId && o.Estado == EstadoMembresia.Activa
                                    && o.FechaVencimiento > m.FechaVencimiento));

        return filtro switch
        {
            FiltroCuotas.Vencidas => ultimas.Where(m => m.FechaVencimiento < hoy),
            FiltroCuotas.PorVencer => ultimas.Where(m => m.FechaVencimiento >= hoy && m.FechaVencimiento <= limite),
            FiltroCuotas.ConDeuda => activas.Where(m => m.FechaInicio <= hoy &&
                m.Precio > (m.Pagos.Where(p => p.Estado == EstadoPago.Pagado).Sum(p => (decimal?)p.Importe) ?? 0)),
            _ => throw new ReglaNegocioException("Filtro de cuotas no válido.")
        };
    }

    private async Task<List<MembresiaDto>> ProyectarAsync(IQueryable<Membresia> query)
    {
        var hoy = reloj.Hoy;
        var filas = await query.AsNoTracking().Select(m => new
        {
            m.Id, m.SocioId,
            SocioNombre = m.Socio.Nombre + " " + m.Socio.Apellido,
            SocioDni = m.Socio.Dni,
            m.PlanId, PlanNombre = m.Plan.Nombre, m.Plan.CantidadAccesos,
            m.FechaInicio, m.FechaVencimiento, m.Precio, m.Estado,
            Actividades = m.Actividades.OrderByDescending(a => a.Importe).ThenBy(a => a.Actividad.Nombre)
                .Select(a => new ParteActividadDto(a.ActividadId, a.Actividad.Nombre, a.Importe)).ToList(),
            Pagado = m.Pagos.Where(p => p.Estado == EstadoPago.Pagado).Sum(p => (decimal?)p.Importe) ?? 0,
            Pendiente = m.Pagos.Where(p => p.Estado == EstadoPago.Pendiente).Sum(p => (decimal?)p.Importe) ?? 0
        }).ToListAsync();

        return filas.Select(f => new MembresiaDto(
            f.Id, f.SocioId, f.SocioNombre, f.SocioDni, f.PlanId, f.PlanNombre, f.CantidadAccesos,
            f.FechaInicio, f.FechaVencimiento, f.Precio, f.Pagado, f.Pendiente,
            f.Estado == EstadoMembresia.Cancelada ? 0 : Math.Max(0, f.Precio - f.Pagado),
            f.Estado,
            CuotaCalculo.Situacion(f.Estado, f.FechaInicio, f.FechaVencimiento, hoy, _diasAviso),
            CuotaCalculo.DiasRestantes(f.FechaVencimiento, hoy),
            f.Actividades)).ToList();
    }

    private static string F(DateOnly fecha) => fecha.ToString("dd/MM/yyyy");
    private static string M(decimal importe) => importe.ToString("C", Ar);
}
