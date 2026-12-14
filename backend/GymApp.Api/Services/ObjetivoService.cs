using GymApp.Api.Data;
using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services.Common;
using Microsoft.EntityFrameworkCore;

namespace GymApp.Api.Services;

/// <summary>Objetivos personales del socio (peso meta y días por semana) y los días que entrenó.</summary>
public interface IObjetivoService
{
    Task<ObjetivosDto> ObtenerAsync(int socioId);
    Task<ObjetivosDto> GuardarAsync(int socioId, GuardarObjetivosRequest request);

    /// <summary>Marca el objetivo de peso como alcanzado si la última medición llegó a la meta. Guarda los cambios.</summary>
    Task RevisarPesoAsync(int socioId);

    /// <summary>Días (en la zona del gimnasio) en que el socio vino al gimnasio o registró un entrenamiento.</summary>
    Task<HashSet<DateOnly>> DiasEntrenadosAsync(int socioId, DateOnly desde, DateOnly hasta);
}

public class ObjetivoService(AppDbContext db, IReloj reloj, IGamificacionService gamificacion) : IObjetivoService
{
    public async Task<ObjetivosDto> ObtenerAsync(int socioId)
    {
        var hoy = reloj.Hoy;
        var objetivos = await db.ObjetivosSocios.AsNoTracking().Where(o => o.SocioId == socioId).ToListAsync();
        var activoPeso = objetivos.FirstOrDefault(o => o.Activo && o.Tipo == TipoObjetivo.PesoCorporal);
        var activoDias = objetivos.FirstOrDefault(o => o.Activo && o.Tipo == TipoObjetivo.DiasPorSemana);

        ObjetivoPesoDto? peso = null;
        if (activoPeso is not null)
        {
            var actual = await UltimoPesoAsync(socioId);
            var inicial = activoPeso.ValorInicial ?? actual ?? activoPeso.Valor;
            peso = new ObjetivoPesoDto(activoPeso.Valor, inicial, actual,
                activoPeso.FechaAlcanzado is not null ? 100 : Porcentaje(inicial, activoPeso.Valor, actual),
                activoPeso.FechaInicio, activoPeso.FechaAlcanzado);
        }

        var logros = objetivos
            .Where(o => o.Tipo == TipoObjetivo.PesoCorporal && o.FechaAlcanzado is not null)
            // La misma meta alcanzada varias veces cuenta como un solo logro (la primera vez).
            .GroupBy(o => o.Valor)
            .Select(g => g.MinBy(o => o.FechaAlcanzado)!)
            .OrderByDescending(o => o.FechaAlcanzado)
            .Select(o => new LogroDto($"Llegaste a tu meta de {o.Valor:0.#} kg", o.FechaAlcanzado!.Value))
            .ToList();

        ObjetivoDiasDto? dias = null;
        if (activoDias is not null)
        {
            var meta = (int)activoDias.Valor;
            var semanas = SemanasDelMes(hoy);
            var entrenados = await DiasEntrenadosAsync(socioId, semanas[0], semanas[^1].AddDays(6));
            var cumplidas = 0;
            foreach (var lunes in semanas)
            {
                var cantidad = entrenados.Count(d => d >= lunes && d <= lunes.AddDays(6));
                if (cantidad < meta) continue;
                cumplidas++;
                var domingo = lunes.AddDays(6);
                logros.Add(new LogroDto($"Entrenaste {cantidad} días la semana del {lunes:dd/MM}", domingo < hoy ? domingo : hoy));
            }

            var lunesActual = Lunes(hoy);
            dias = new ObjetivoDiasDto(meta, entrenados.Count(d => d >= lunesActual && d <= hoy), cumplidas, semanas.Count);
        }

        return new ObjetivosDto(peso, dias, logros.OrderByDescending(l => l.Fecha).ToList());
    }

    public async Task<ObjetivosDto> GuardarAsync(int socioId, GuardarObjetivosRequest request)
    {
        if (request.PesoMeta is < 30 or > 300)
            throw new ReglaNegocioException("La meta de peso tiene que estar entre 30 y 300 kg.");
        if (request.DiasPorSemana is < 1 or > 7)
            throw new ReglaNegocioException("Los días por semana tienen que ser entre 1 y 7.");

        var hoy = reloj.Hoy;
        var activos = await db.ObjetivosSocios.Where(o => o.SocioId == socioId && o.Activo).ToListAsync();

        // Peso meta
        var pesoActivo = activos.FirstOrDefault(o => o.Tipo == TipoObjetivo.PesoCorporal);
        if (request.PesoMeta is { } pesoPedido)
        {
            var metaPeso = Math.Round(pesoPedido, 1);
            if (pesoActivo is null || pesoActivo.Valor != metaPeso)
            {
                var actual = await UltimoPesoAsync(socioId)
                    ?? throw new ReglaNegocioException("Cargá tu peso actual en Evolución antes de fijar una meta de peso.");
                if (actual == metaPeso)
                    throw new ReglaNegocioException("La meta tiene que ser distinta de tu peso actual.");
                if (pesoActivo is not null) pesoActivo.Activo = false;
                db.ObjetivosSocios.Add(new ObjetivoSocio
                {
                    SocioId = socioId, Tipo = TipoObjetivo.PesoCorporal, Valor = metaPeso, ValorInicial = actual, FechaInicio = hoy
                });
            }
        }
        else if (pesoActivo is not null)
        {
            pesoActivo.Activo = false;
        }

        // Días por semana
        var diasActivo = activos.FirstOrDefault(o => o.Tipo == TipoObjetivo.DiasPorSemana);
        if (request.DiasPorSemana is { } metaDias)
        {
            if (diasActivo is null || diasActivo.Valor != metaDias)
            {
                if (diasActivo is not null) diasActivo.Activo = false;
                db.ObjetivosSocios.Add(new ObjetivoSocio
                {
                    SocioId = socioId, Tipo = TipoObjetivo.DiasPorSemana, Valor = metaDias, FechaInicio = hoy
                });
            }
        }
        else if (diasActivo is not null)
        {
            diasActivo.Activo = false;
        }

        // Primero se desactivan los anteriores: el índice único filtrado no admite dos activos a la vez.
        await using var tx = await db.Database.BeginTransactionAsync();
        var nuevos = db.ChangeTracker.Entries<ObjetivoSocio>().Where(e => e.State == EntityState.Added).ToList();
        foreach (var e in nuevos) e.State = EntityState.Detached;
        await db.SaveChangesAsync();
        foreach (var e in nuevos) db.ObjetivosSocios.Add(e.Entity);
        await db.SaveChangesAsync();
        await tx.CommitAsync();

        await RevisarPesoAsync(socioId);
        return await ObtenerAsync(socioId);
    }

    public async Task RevisarPesoAsync(int socioId)
    {
        var objetivo = await db.ObjetivosSocios
            .FirstOrDefaultAsync(o => o.SocioId == socioId && o.Activo && o.Tipo == TipoObjetivo.PesoCorporal && o.FechaAlcanzado == null);
        if (objetivo?.ValorInicial is not { } inicial) return;

        var ultima = await db.MedicionesCorporales.AsNoTracking()
            .Where(m => m.SocioId == socioId && m.Peso != null && m.Fecha >= objetivo.FechaInicio)
            .OrderByDescending(m => m.Fecha)
            .Select(m => new { m.Fecha, Peso = m.Peso!.Value })
            .FirstOrDefaultAsync();
        if (ultima is null) return;

        var bajar = objetivo.Valor < inicial;
        if (bajar ? ultima.Peso <= objetivo.Valor : ultima.Peso >= objetivo.Valor)
        {
            objetivo.FechaAlcanzado = ultima.Fecha;
            await db.SaveChangesAsync();
            await gamificacion.ProcesarSocioAsync(socioId);
        }
    }

    public async Task<HashSet<DateOnly>> DiasEntrenadosAsync(int socioId, DateOnly desde, DateOnly hasta)
    {
        var desdeUtc = reloj.InicioDelDiaUtc(desde);
        var hastaUtc = reloj.InicioDelDiaUtc(hasta.AddDays(1));
        var entradas = await db.Asistencias.AsNoTracking()
            .Where(a => a.SocioId == socioId && a.FechaEntrada >= desdeUtc && a.FechaEntrada < hastaUtc)
            .Select(a => a.FechaEntrada)
            .ToListAsync();
        var sesiones = await db.SesionesEntrenamiento.AsNoTracking()
            .Where(s => s.SocioId == socioId && s.Fecha >= desde && s.Fecha <= hasta)
            .Select(s => s.Fecha)
            .ToListAsync();

        var dias = entradas.Select(e => DateOnly.FromDateTime(reloj.ALocal(e))).ToHashSet();
        dias.UnionWith(sesiones);
        return dias;
    }

    private Task<decimal?> UltimoPesoAsync(int socioId) =>
        db.MedicionesCorporales.AsNoTracking()
            .Where(m => m.SocioId == socioId && m.Peso != null)
            .OrderByDescending(m => m.Fecha)
            .Select(m => m.Peso)
            .FirstOrDefaultAsync();

    private static int Porcentaje(decimal inicial, decimal meta, decimal? actual)
    {
        if (actual is null || inicial == meta) return 0;
        var avance = (inicial - actual.Value) / (inicial - meta);
        return (int)Math.Round(Math.Clamp(avance, 0, 1) * 100);
    }

    private static DateOnly Lunes(DateOnly dia) => dia.AddDays(-(((int)dia.DayOfWeek + 6) % 7));

    /// <summary>Lunes de las semanas que empiezan en el mes en curso, hasta hoy.</summary>
    private static List<DateOnly> SemanasDelMes(DateOnly hoy)
    {
        var primero = new DateOnly(hoy.Year, hoy.Month, 1);
        var lunes = Lunes(primero);
        if (lunes < primero) lunes = lunes.AddDays(7);
        var semanas = new List<DateOnly>();
        for (; lunes <= hoy; lunes = lunes.AddDays(7)) semanas.Add(lunes);
        // Si el mes todavía no tuvo un lunes (empezó hace pocos días), se toma la semana en curso.
        if (semanas.Count == 0) semanas.Add(Lunes(hoy));
        return semanas;
    }
}
