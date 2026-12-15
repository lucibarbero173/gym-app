using GymApp.Api.Data;
using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GymApp.Api.Services;

/// <summary>Gym Intelligence: los números del negocio de un mes y su evolución.</summary>
public interface IIntelligenceService
{
    Task<IntelligenceDto> ObtenerAsync(int anio, int mes);
    Task<IReadOnlyList<IntelligenceMesDto>> SerieAsync(int meses);
}

public class IntelligenceService(
    AppDbContext db,
    IRiesgoService riesgo,
    IReloj reloj,
    IOptions<NegocioOptions> negocio,
    IOptions<GimnasioOptions> gimnasio) : IIntelligenceService
{
    private readonly NegocioOptions _op = negocio.Value;

    private sealed record Cuota(int Id, int SocioId, DateOnly Inicio, DateOnly Vencimiento);

    public async Task<IntelligenceDto> ObtenerAsync(int anio, int mes)
    {
        var hoy = reloj.Hoy;
        if (anio < 2000 || mes < 1 || mes > 12) throw new ReglaNegocioException("El mes no es válido.");
        var inicio = new DateOnly(anio, mes, 1);
        var fin = inicio.AddMonths(1).AddDays(-1);
        if (inicio > hoy) throw new ReglaNegocioException("El mes todavía no empezó.");
        var esActual = fin >= hoy;
        var corte = esActual ? hoy : fin;

        var socios = await SociosAsync(inicio, fin, corte);
        var finanzas = await FinanzasAsync(inicio, fin, esActual);
        var uso = await UsoAsync(inicio, fin, corte);

        var profesores = await db.Profesores.AsNoTracking()
            .Where(p => p.Activo)
            .Select(p => new
            {
                p.Id,
                Nombre = p.Nombre + " " + p.Apellido,
                Alumnos = db.Rutinas.Where(r => r.ProfesorId == p.Id && r.Estado == EstadoRutina.Activa).Select(r => r.SocioId).Distinct().Count()
            })
            .OrderByDescending(p => p.Alumnos).ThenBy(p => p.Nombre)
            .Take(5)
            .Select(p => new ProfesorAlumnosDto(p.Id, p.Nombre, p.Alumnos))
            .ToListAsync();

        var riesgos = await riesgo.CalcularAsync();
        var resumenRiesgo = new RiesgoResumenDto(
            riesgos.Count(r => r.Nivel == NivelRiesgo.Alto),
            riesgos.Count(r => r.Nivel == NivelRiesgo.Medio),
            riesgos.Where(r => r.Nivel != NivelRiesgo.Bajo).Take(5).ToList());

        return new IntelligenceDto(inicio.ToString("yyyy-MM"), esActual, socios, finanzas, uso, profesores, resumenRiesgo,
            gimnasio.Value.ConActividades ? await ActividadesAsync(inicio, fin) : null);
    }

    public async Task<IReadOnlyList<IntelligenceMesDto>> SerieAsync(int meses)
    {
        meses = Math.Clamp(meses, 1, 24);
        var hoy = reloj.Hoy;
        var primero = new DateOnly(hoy.Year, hoy.Month, 1).AddMonths(-(meses - 1));
        var resultado = new List<IntelligenceMesDto>(meses);

        for (var inicio = primero; inicio <= hoy; inicio = inicio.AddMonths(1))
        {
            var fin = inicio.AddMonths(1).AddDays(-1);
            var corte = fin >= hoy ? hoy : fin;
            var ingresos = await IngresosAsync(inicio, fin);
            var gastos = await GastosAsync(inicio, fin);
            var nuevos = await NuevosAsync(inicio, fin);
            var bajas = (await BajasAsync(inicio, corte)).Count;
            var activos = await ActivosAsync(inicio, fin);
            resultado.Add(new IntelligenceMesDto(inicio.ToString("yyyy-MM"), ingresos, gastos, ingresos - gastos, nuevos, bajas, activos));
        }
        return resultado;
    }

    // ---------- Socios ----------

    private async Task<SociosMesDto> SociosAsync(DateOnly inicio, DateOnly fin, DateOnly corte)
    {
        var activos = await ActivosAsync(inicio, fin);
        var finUtc = reloj.InicioDelDiaUtc(fin.AddDays(1));
        var inscriptos = await db.Socios.CountAsync(s => s.FechaInscripcion < finUtc);
        var nuevos = await NuevosAsync(inicio, fin);
        var bajas = await BajasAsync(inicio, corte);

        // Renovación de las cuotas que vencieron en el mes (hasta ayer).
        var hoy = reloj.Hoy;
        var hastaVenc = fin < hoy ? fin : hoy.AddDays(-1);
        var (renovadas, noRenovadas, enPlazo) = hastaVenc < inicio ? (0, 0, 0) : await RenovacionAsync(inicio, hastaVenc);
        double? porcentaje = renovadas + noRenovadas > 0 ? Math.Round(100.0 * renovadas / (renovadas + noRenovadas), 1) : null;

        return new SociosMesDto(activos, Math.Max(0, inscriptos - activos), nuevos, bajas.Count, bajas, renovadas, noRenovadas, enPlazo, porcentaje);
    }

    private Task<int> ActivosAsync(DateOnly inicio, DateOnly fin) =>
        db.Membresias.Where(m => m.Estado == EstadoMembresia.Activa && m.FechaInicio <= fin && m.FechaVencimiento >= inicio)
            .Select(m => m.SocioId).Distinct().CountAsync();

    private Task<int> NuevosAsync(DateOnly inicio, DateOnly fin)
    {
        var desde = reloj.InicioDelDiaUtc(inicio);
        var hasta = reloj.InicioDelDiaUtc(fin.AddDays(1));
        return db.Socios.CountAsync(s => s.FechaInscripcion >= desde && s.FechaInscripcion < hasta);
    }

    /// <summary>
    /// Bajas con fecha entre <paramref name="desde"/> y <paramref name="hasta"/>:
    /// socios que no renovaron dentro de <see cref="NegocioOptions.DiasParaBaja"/> días del vencimiento
    /// (la baja cuenta el día que se cumple el plazo) o que pasaron a Inactivo. Cada socio cuenta una vez por mes.
    /// </summary>
    private async Task<List<SocioBreveDto>> BajasAsync(DateOnly desde, DateOnly hasta)
    {
        var plazo = _op.DiasParaBaja;
        var vencDesde = desde.AddDays(-plazo);
        var vencHasta = hasta.AddDays(-plazo);

        var sinRenovar = await db.Membresias.AsNoTracking()
            .Where(m => m.Estado == EstadoMembresia.Activa && m.FechaVencimiento >= vencDesde && m.FechaVencimiento <= vencHasta)
            .Where(m => !db.Membresias.Any(o => o.SocioId == m.SocioId && o.Id != m.Id && o.Estado == EstadoMembresia.Activa
                && o.FechaInicio > m.FechaInicio && o.FechaInicio <= m.FechaVencimiento.AddDays(plazo)))
            .Select(m => new { m.SocioId, Nombre = m.Socio.Nombre + " " + m.Socio.Apellido, m.FechaVencimiento })
            .ToListAsync();

        var desdeUtc = reloj.InicioDelDiaUtc(desde);
        var hastaUtc = reloj.InicioDelDiaUtc(hasta.AddDays(1));
        var inactivos = await db.Socios.AsNoTracking()
            .Where(s => s.FechaBaja >= desdeUtc && s.FechaBaja < hastaUtc)
            .Select(s => new { s.Id, Nombre = s.Nombre + " " + s.Apellido, s.FechaBaja })
            .ToListAsync();

        var bajas = new Dictionary<int, SocioBreveDto>();
        foreach (var i in inactivos)
            bajas[i.Id] = new SocioBreveDto(i.Id, i.Nombre, $"Pasó a inactivo el {reloj.ALocal(i.FechaBaja!.Value):dd/MM}");
        foreach (var m in sinRenovar.OrderByDescending(m => m.FechaVencimiento))
            bajas.TryAdd(m.SocioId, new SocioBreveDto(m.SocioId, m.Nombre, $"No renovó (venció el {m.FechaVencimiento:dd/MM})"));
        return bajas.Values.OrderBy(b => b.Nombre).ToList();
    }

    /// <summary>De las cuotas que vencieron en el período: renovadas, no renovadas (plazo cumplido) y todavía en plazo.</summary>
    private async Task<(int Renovadas, int NoRenovadas, int EnPlazo)> RenovacionAsync(DateOnly desde, DateOnly hasta)
    {
        var plazo = _op.DiasParaBaja;
        var hoy = reloj.Hoy;
        var vencidas = await db.Membresias.AsNoTracking()
            .Where(m => m.Estado == EstadoMembresia.Activa && m.FechaVencimiento >= desde && m.FechaVencimiento <= hasta)
            .Select(m => new
            {
                m.FechaVencimiento,
                Renovada = db.Membresias.Any(o => o.SocioId == m.SocioId && o.Id != m.Id && o.Estado == EstadoMembresia.Activa
                    && o.FechaInicio > m.FechaInicio && o.FechaInicio <= m.FechaVencimiento.AddDays(plazo))
            })
            .ToListAsync();

        var renovadas = vencidas.Count(v => v.Renovada);
        var noRenovadas = vencidas.Count(v => !v.Renovada && v.FechaVencimiento.AddDays(plazo) < hoy);
        return (renovadas, noRenovadas, vencidas.Count - renovadas - noRenovadas);
    }

    // ---------- Finanzas ----------

    private async Task<FinanzasMesDto> FinanzasAsync(DateOnly inicio, DateOnly fin, bool esActual)
    {
        var ingresos = await IngresosAsync(inicio, fin);
        var porCategoria = await db.Gastos.AsNoTracking()
            .Where(g => g.Estado == EstadoGasto.Registrado && g.Fecha >= inicio && g.Fecha <= fin)
            .GroupBy(g => new { g.CategoriaId, g.Categoria.Nombre })
            .Select(x => new TotalCategoriaDto(x.Key.CategoriaId, x.Key.Nombre, x.Sum(g => g.Importe)))
            .ToListAsync();
        var gastos = porCategoria.Sum(c => c.Total);
        var resultado = ingresos - gastos;
        double? margen = ingresos > 0 ? Math.Round((double)(resultado / ingresos) * 100, 1) : null;

        return new FinanzasMesDto(ingresos, gastos, resultado, margen,
            porCategoria.OrderByDescending(c => c.Total).ToList(),
            esActual ? await ProyeccionAsync(inicio, fin, ingresos) : null);
    }

    private async Task<decimal> IngresosAsync(DateOnly inicio, DateOnly fin)
    {
        var desde = reloj.InicioDelDiaUtc(inicio);
        var hasta = reloj.InicioDelDiaUtc(fin.AddDays(1));
        return await db.Pagos.Where(p => p.Estado == EstadoPago.Pagado && p.Fecha >= desde && p.Fecha < hasta)
            .SumAsync(p => (decimal?)p.Importe) ?? 0;
    }

    private async Task<decimal> GastosAsync(DateOnly inicio, DateOnly fin) =>
        await db.Gastos.Where(g => g.Estado == EstadoGasto.Registrado && g.Fecha >= inicio && g.Fecha <= fin)
            .SumAsync(g => (decimal?)g.Importe) ?? 0;

    /// <summary>
    /// Lo cobrado + lo que falta cobrar de las cuotas que empiezan este mes
    /// + las cuotas que vencen en lo que queda del mes sin renovación cargada × la tasa de renovación reciente × el precio de su plan.
    /// </summary>
    private async Task<ProyeccionDto> ProyeccionAsync(DateOnly inicio, DateOnly fin, decimal cobrado)
    {
        var hoy = reloj.Hoy;
        var saldo = await db.Membresias.AsNoTracking()
            .Where(m => m.Estado == EstadoMembresia.Activa && m.FechaInicio >= inicio && m.FechaInicio <= fin)
            .Select(m => m.Precio - (m.Pagos.Where(p => p.Estado == EstadoPago.Pagado).Sum(p => (decimal?)p.Importe) ?? 0))
            .ToListAsync();
        var saldoMes = saldo.Where(s => s > 0).Sum();

        // Las que vencen antes de fin de mes: su renovación empezaría dentro del mes.
        var porRenovar = await db.Membresias.AsNoTracking()
            .Where(m => m.Estado == EstadoMembresia.Activa && m.Socio.Estado == EstadoSocio.Activo
                && m.FechaVencimiento >= hoy && m.FechaVencimiento < fin)
            .Where(m => !db.Membresias.Any(o => o.SocioId == m.SocioId && o.Id != m.Id && o.Estado == EstadoMembresia.Activa && o.FechaInicio > m.FechaInicio))
            .Select(m => m.Plan.Activo ? m.Plan.Precio : m.Precio)
            .ToListAsync();

        // Tasa de renovación de los últimos 3 meses con plazo cumplido.
        var (r, n, _) = await RenovacionAsync(hoy.AddDays(-90 - _op.DiasParaBaja), hoy.AddDays(-_op.DiasParaBaja - 1));
        var tasa = r + n > 0 ? (double)r / (r + n) : 0;
        var esperadas = Math.Round(porRenovar.Sum() * (decimal)tasa, 2);

        return new ProyeccionDto(cobrado + saldoMes + esperadas, cobrado, saldoMes, esperadas, porRenovar.Count, Math.Round(tasa * 100, 1));
    }

    // ---------- Actividades ----------

    private const string SinActividad = "Sin actividad";

    /// <summary>Socios e ingresos del mes por actividad. Los ingresos suman lo mismo que el total del mes.</summary>
    private async Task<IReadOnlyList<ActividadMesDto>> ActividadesAsync(DateOnly inicio, DateOnly fin)
    {
        var desde = reloj.InicioDelDiaUtc(inicio);
        var hasta = reloj.InicioDelDiaUtc(fin.AddDays(1));
        var cuotas = await db.Membresias.AsNoTracking()
            .Where(m => (m.Estado == EstadoMembresia.Activa && m.FechaInicio <= fin && m.FechaVencimiento >= inicio)
                || m.Pagos.Any(p => p.Estado == EstadoPago.Pagado && p.Fecha >= desde && p.Fecha < hasta))
            .Select(m => new
            {
                m.SocioId,
                Vigente = m.Estado == EstadoMembresia.Activa && m.FechaInicio <= fin && m.FechaVencimiento >= inicio,
                Cobrado = m.Pagos.Where(p => p.Estado == EstadoPago.Pagado && p.Fecha >= desde && p.Fecha < hasta).Sum(p => (decimal?)p.Importe) ?? 0,
                Partes = m.Actividades.OrderBy(a => a.ActividadId).Select(a => new { a.ActividadId, a.Actividad.Nombre, a.Importe }).ToList()
            })
            .ToListAsync();

        var filas = cuotas.SelectMany(c =>
        {
            if (c.Partes.Count == 0)
                return [(Id: (int?)null, Nombre: SinActividad, c.SocioId, c.Vigente, Importe: c.Cobrado)];
            var importes = RepartoActividades.Repartir(c.Partes.Select(p => p.Importe).ToList(), c.Cobrado);
            return c.Partes.Select((p, i) => (Id: (int?)p.ActividadId, p.Nombre, c.SocioId, c.Vigente, Importe: importes[i]));
        });

        return filas.GroupBy(f => (f.Id, f.Nombre))
            .Select(g => new ActividadMesDto(g.Key.Id, g.Key.Nombre,
                g.Where(f => f.Vigente).Select(f => f.SocioId).Distinct().Count(), g.Sum(f => f.Importe)))
            .OrderBy(a => a.ActividadId is null).ThenByDescending(a => a.Ingresos).ThenBy(a => a.Actividad)
            .ToList();
    }

    // ---------- Uso ----------

    private async Task<UsoMesDto> UsoAsync(DateOnly inicio, DateOnly fin, DateOnly corte)
    {
        var desde = reloj.InicioDelDiaUtc(inicio);
        var hasta = reloj.InicioDelDiaUtc(fin.AddDays(1));
        var entradas = await db.Asistencias.AsNoTracking()
            .Where(a => a.FechaEntrada >= desde && a.FechaEntrada < hasta)
            .Select(a => a.FechaEntrada)
            .ToListAsync();
        var pico = entradas
            .Select(reloj.ALocal)
            .GroupBy(l => (Dia: (DiaSemana)(((int)l.DayOfWeek + 6) % 7), l.Hour))
            .Select(g => new FranjaConcurridaDto(g.Key.Dia, g.Key.Hour, g.Count()))
            .OrderByDescending(f => f.Visitas).ThenBy(f => f.Dia).ThenBy(f => f.Hora)
            .Take(3)
            .ToList();

        // Regularidad: socios con cuota vigente al día de corte, con N visitas por semana en las 4 semanas anteriores.
        var conCuota = await db.Membresias.AsNoTracking()
            .Where(m => m.Estado == EstadoMembresia.Activa && m.FechaInicio <= corte && m.FechaVencimiento >= corte)
            .Select(m => m.SocioId).Distinct().ToListAsync();
        var desdeVentana = reloj.InicioDelDiaUtc(corte.AddDays(-27));
        var hastaVentana = reloj.InicioDelDiaUtc(corte.AddDays(1));
        var visitas = await db.Asistencias.AsNoTracking()
            .Where(a => conCuota.Contains(a.SocioId) && a.FechaEntrada >= desdeVentana && a.FechaEntrada < hastaVentana)
            .Select(a => new { a.SocioId, a.FechaEntrada })
            .ToListAsync();
        var minimo = _op.VisitasSemanalesRegular * 4;
        var regulares = visitas
            .GroupBy(v => v.SocioId)
            .Count(g => g.Select(v => DateOnly.FromDateTime(reloj.ALocal(v.FechaEntrada))).Distinct().Count() >= minimo);
        double? porcentaje = conCuota.Count > 0 ? Math.Round(100.0 * regulares / conCuota.Count, 1) : null;

        return new UsoMesDto(conCuota.Count, regulares, porcentaje, entradas.Count, pico);
    }
}
