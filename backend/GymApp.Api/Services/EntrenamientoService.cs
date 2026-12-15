using GymApp.Api.Data;
using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GymApp.Api.Services;

public interface IEntrenamientoService
{
    // Socio autenticado
    Task<MiRutinaDto?> ObtenerMiRutinaAsync();
    Task<ResultadoSesionDto> RegistrarSesionAsync(RegistrarSesionRequest request);
    Task<IReadOnlyList<SesionDto>> ListarMisSesionesAsync();
    Task<ProgresoEjercicioDto> MiProgresoAsync(int ejercicioId);
    /// <summary>Progreso de todos los ejercicios de mi rutina activa (y de los que hice antes).</summary>
    Task<IReadOnlyList<ProgresoEjercicioDto>> MiProgresoGeneralAsync();

    // Compartido con profesor / admin
    Task<IReadOnlyList<SesionDto>> ListarSesionesAsync(int socioId, int cantidad);
    Task<IReadOnlyList<ProgresoEjercicioDto>> ProgresoAsync(int socioId, IReadOnlyList<int> ejercicioIds);

    /// <summary>Sugerencias de subir la carga de la rutina activa de cada socio.</summary>
    Task<Dictionary<int, List<SugerenciaCargaDto>>> SugerenciasAsync(IReadOnlyCollection<int> socioIds);
}

public class EntrenamientoService(
    AppDbContext db,
    ISocioService socios,
    IUsuarioActual usuarioActual,
    IReloj reloj,
    IOptions<GimnasioOptions> gimnasio,
    IGamificacionService gamificacion) : IEntrenamientoService
{
    private readonly int _sesionesParaSubir = Math.Max(1, gimnasio.Value.SesionesParaSubirCarga);

    private async Task<int> SocioActualAsync() => await socios.ObtenerIdPorUsuarioAsync(usuarioActual.IdRequerido);

    public async Task<MiRutinaDto?> ObtenerMiRutinaAsync()
    {
        var socioId = await SocioActualAsync();
        var rutina = await RutinaActivaAsync(socioId);
        if (rutina is null) return null;

        var hoy = reloj.Hoy;
        var prescripciones = rutina.Dias.SelectMany(d => d.Ejercicios).ToList();
        var ejercicioIds = prescripciones.Select(e => e.EjercicioId).Distinct().ToList();

        // Última vez que hizo cada ejercicio (en esta u otra rutina), para precargar los valores.
        var recientes = await db.RegistrosSeries.AsNoTracking()
            .Where(r => r.Sesion.SocioId == socioId && ejercicioIds.Contains(r.EjercicioId) && r.Sesion.Fecha >= hoy.AddDays(-180))
            .Select(r => new { r.EjercicioId, r.RutinaEjercicioId, r.SesionId, r.Sesion.Fecha, r.Sesion.FechaRegistro, r.NumeroSerie, r.Repeticiones, r.Segundos, r.Peso })
            .ToListAsync();
        var ultimoRegistro = recientes.Where(r => r.RutinaEjercicioId != null)
            .GroupBy(r => r.RutinaEjercicioId!.Value)
            .ToDictionary(g => g.Key, g => g.Max(r => r.FechaRegistro));
        var ultimaVez = recientes
            .GroupBy(r => r.EjercicioId)
            .ToDictionary(g => g.Key, g =>
            {
                var ultima = g.OrderByDescending(r => r.Fecha).ThenByDescending(r => r.SesionId).First().SesionId;
                var series = g.Where(r => r.SesionId == ultima).OrderBy(r => r.NumeroSerie).ToList();
                return (Fecha: series[0].Fecha, Series: series.Select(s => new SerieRealizadaDto(s.NumeroSerie, s.Repeticiones, s.Segundos, s.Peso)).ToList());
            });

        var sugerencias = (await SugerenciasAsync([socioId])).GetValueOrDefault(socioId, []).ToDictionary(s => s.RutinaEjercicioId);

        var sesiones = await db.SesionesEntrenamiento.AsNoTracking()
            .Where(s => s.SocioId == socioId && s.RutinaId == rutina.Id)
            .OrderByDescending(s => s.Fecha).ThenByDescending(s => s.Id)
            .Select(s => new { s.RutinaDiaId, s.Fecha })
            .Take(60)
            .ToListAsync();
        var hechosHoy = sesiones.Where(s => s.Fecha == hoy).Select(s => s.RutinaDiaId).ToHashSet();
        var inicioMes = new DateOnly(hoy.Year, hoy.Month, 1);

        var dias = rutina.Dias.OrderBy(d => d.Orden).ToList();
        var diaSugerido = DiaSugerido(dias, DiasSemana.De(hoy.DayOfWeek), sesiones.FirstOrDefault()?.RutinaDiaId);

        return new MiRutinaDto(
            rutina.Id, rutina.Nombre, rutina.Objetivo, $"{rutina.Profesor.Nombre} {rutina.Profesor.Apellido}",
            rutina.FechaInicio, rutina.FechaFin, rutina.Observaciones, diaSugerido,
            sesiones.Count(s => s.Fecha >= inicioMes),
            dias.Select(d => new MiDiaDto(
                d.Id, d.Orden, d.Nombre, DiasSemana.DeMascara(d.DiasSemana), hechosHoy.Contains(d.Id),
                d.Ejercicios.OrderBy(e => e.Orden).Select(e =>
                {
                    var u = ultimaVez.GetValueOrDefault(e.EjercicioId);
                    // Si ya hizo este día hoy, al corregirlo tiene que ver lo que cargó, no el peso nuevo.
                    var pesoNuevo = e.PesoSugerido is not null && !hechosHoy.Contains(d.Id)
                        && e.FechaPesoSugerido > ultimoRegistro.GetValueOrDefault(e.Id);
                    return new MiEjercicioDto(RutinaService.AEjercicioDto(e), u.Series ?? [], u.Series is null ? null : u.Fecha,
                        sugerencias.GetValueOrDefault(e.Id), pesoNuevo);
                }).ToList())).ToList());
    }

    /// <summary>El día asignado a hoy; si no hay, el siguiente al último que hizo; si nunca entrenó, el primero.</summary>
    private static int? DiaSugerido(List<RutinaDia> dias, DiaSemana hoy, int? ultimoDiaHecho)
    {
        if (dias.Count == 0) return null;
        var deHoy = dias.FirstOrDefault(d => DiasSemana.Contiene(d.DiasSemana, hoy));
        if (deHoy is not null) return deHoy.Id;
        var indice = dias.FindIndex(d => d.Id == ultimoDiaHecho);
        return dias[(indice + 1) % dias.Count].Id;
    }

    public async Task<ResultadoSesionDto> RegistrarSesionAsync(RegistrarSesionRequest request)
    {
        var socioId = await SocioActualAsync();
        var rutina = await RutinaActivaAsync(socioId)
            ?? throw new ReglaNegocioException("No tenés una rutina activa. Pedile una a tu profesor.");
        var dia = rutina.Dias.FirstOrDefault(d => d.Id == request.RutinaDiaId)
            ?? throw new ReglaNegocioException("Ese día no es parte de tu rutina actual. Actualizá la página.");

        var prescripciones = dia.Ejercicios.ToDictionary(e => e.Id);
        var registros = new List<RegistroSerie>();
        foreach (var ej in request.Ejercicios)
        {
            if (!prescripciones.TryGetValue(ej.RutinaEjercicioId!.Value, out var p))
                throw new ReglaNegocioException("Uno de los ejercicios ya no está en tu rutina. Actualizá la página.");
            if (ej.Series.Count > 20) throw new ReglaNegocioException($"{p.Ejercicio.Nombre}: son demasiadas series.");

            var numero = 0;
            foreach (var s in ej.Series)
            {
                if (s.Repeticiones is null && s.Segundos is null) continue; // serie no hecha
                registros.Add(new RegistroSerie
                {
                    EjercicioId = p.EjercicioId,
                    RutinaEjercicioId = p.Id,
                    NumeroSerie = ++numero,
                    Repeticiones = s.Repeticiones,
                    Segundos = s.Segundos,
                    Peso = s.Peso
                });
            }
        }
        if (registros.Count == 0)
            throw new ReglaNegocioException("Marcá al menos una serie para guardar el entrenamiento.");

        // Si ya registró este día hoy, se reemplaza (por ejemplo, si lo corrige).
        var hoy = reloj.Hoy;
        var sesion = await db.SesionesEntrenamiento.Include(s => s.Series)
            .FirstOrDefaultAsync(s => s.SocioId == socioId && s.RutinaDiaId == dia.Id && s.Fecha == hoy);
        if (sesion is null)
        {
            sesion = new SesionEntrenamiento { SocioId = socioId, RutinaId = rutina.Id, RutinaDiaId = dia.Id, Fecha = hoy };
            db.SesionesEntrenamiento.Add(sesion);
        }
        else
        {
            db.RegistrosSeries.RemoveRange(sesion.Series);
            sesion.Series.Clear();
        }
        sesion.NombreDia = dia.Nombre;
        sesion.FechaRegistro = reloj.AhoraUtc;
        sesion.Comentario = string.IsNullOrWhiteSpace(request.Comentario) ? null : request.Comentario.Trim();
        sesion.Series.AddRange(registros);
        await db.SaveChangesAsync();
        await gamificacion.ProcesarSocioAsync(socioId);

        var hechos = registros.Select(r => r.RutinaEjercicioId).ToHashSet();
        var sugerencias = (await SugerenciasAsync([socioId])).GetValueOrDefault(socioId, [])
            .Where(s => hechos.Contains(s.RutinaEjercicioId)).ToList();
        var dto = (await ListarSesionesAsync(socioId, 1, sesion.Id)).Single();
        return new ResultadoSesionDto(dto, sugerencias);
    }

    public async Task<IReadOnlyList<SesionDto>> ListarMisSesionesAsync() => await ListarSesionesAsync(await SocioActualAsync(), 30);

    public async Task<ProgresoEjercicioDto> MiProgresoAsync(int ejercicioId)
    {
        var progreso = await ProgresoAsync(await SocioActualAsync(), [ejercicioId]);
        return progreso.FirstOrDefault() ?? throw new NoEncontradoException("El ejercicio no existe.");
    }

    public async Task<IReadOnlyList<ProgresoEjercicioDto>> MiProgresoGeneralAsync()
    {
        var socioId = await SocioActualAsync();
        // Primero los de la rutina activa (en orden), después el resto de lo que registró alguna vez.
        var deLaRutina = await db.RutinaEjercicios.AsNoTracking()
            .Where(e => e.RutinaDia.Rutina.SocioId == socioId && e.RutinaDia.Rutina.Estado == EstadoRutina.Activa)
            .OrderBy(e => e.RutinaDia.Orden).ThenBy(e => e.Orden)
            .Select(e => e.EjercicioId)
            .ToListAsync();
        var registrados = await db.RegistrosSeries.AsNoTracking()
            .Where(r => r.Sesion.SocioId == socioId)
            .Select(r => r.EjercicioId).Distinct()
            .ToListAsync();
        var ids = deLaRutina.Concat(registrados).Distinct().ToList();
        return await ProgresoAsync(socioId, ids);
    }

    public Task<IReadOnlyList<SesionDto>> ListarSesionesAsync(int socioId, int cantidad) => ListarSesionesAsync(socioId, cantidad, null);

    private async Task<IReadOnlyList<SesionDto>> ListarSesionesAsync(int socioId, int cantidad, long? sesionId)
    {
        var query = db.SesionesEntrenamiento.AsNoTracking().Where(s => s.SocioId == socioId);
        if (sesionId is not null) query = query.Where(s => s.Id == sesionId);
        var sesiones = await query
            .OrderByDescending(s => s.Fecha).ThenByDescending(s => s.Id)
            .Take(Math.Clamp(cantidad, 1, 100))
            .Select(s => new
            {
                s.Id, s.Fecha, s.FechaRegistro, s.NombreDia, s.Comentario,
                Series = s.Series.OrderBy(r => r.Id).Select(r => new { r.EjercicioId, r.Ejercicio.Nombre, r.NumeroSerie, r.Repeticiones, r.Segundos, r.Peso }).ToList()
            })
            .AsSplitQuery()
            .ToListAsync();

        return sesiones.Select(s => new SesionDto(
            s.Id, s.Fecha, s.FechaRegistro, s.NombreDia, s.Comentario,
            s.Series.GroupBy(r => new { r.EjercicioId, r.Nombre })
                .Select(g => new EjercicioRealizadoDto(g.Key.EjercicioId, g.Key.Nombre,
                    g.Select(r => new SerieRealizadaDto(r.NumeroSerie, r.Repeticiones, r.Segundos, r.Peso)).ToList()))
                .ToList())).ToList();
    }

    public async Task<IReadOnlyList<ProgresoEjercicioDto>> ProgresoAsync(int socioId, IReadOnlyList<int> ejercicioIds)
    {
        var nombres = await db.Ejercicios.AsNoTracking().Where(e => ejercicioIds.Contains(e.Id)).ToDictionaryAsync(e => e.Id, e => e.Nombre);
        var filas = await db.RegistrosSeries.AsNoTracking()
            .Where(r => r.Sesion.SocioId == socioId && ejercicioIds.Contains(r.EjercicioId))
            .Select(r => new { r.EjercicioId, r.Sesion.Fecha, r.Repeticiones, r.Peso })
            .ToListAsync();
        var porEjercicio = filas.ToLookup(f => f.EjercicioId);

        return ejercicioIds.Where(nombres.ContainsKey).Select(id => new ProgresoEjercicioDto(id, nombres[id],
            porEjercicio[id].GroupBy(f => f.Fecha).OrderBy(g => g.Key).Select(g => new PuntoProgresoDto(
                g.Key,
                g.Max(f => f.Peso),
                g.Sum(f => f.Repeticiones ?? 0),
                g.Sum(f => (f.Peso ?? 0) * (f.Repeticiones ?? 0)),
                g.Count())).ToList())).ToList();
    }

    public async Task<Dictionary<int, List<SugerenciaCargaDto>>> SugerenciasAsync(IReadOnlyCollection<int> socioIds)
    {
        var resultado = new Dictionary<int, List<SugerenciaCargaDto>>();
        if (socioIds.Count == 0) return resultado;

        var prescripciones = await db.RutinaEjercicios.AsNoTracking()
            .Include(e => e.Ejercicio)
            .Where(e => socioIds.Contains(e.RutinaDia.Rutina.SocioId) && e.RutinaDia.Rutina.Estado == EstadoRutina.Activa)
            .Select(e => new { Prescripcion = e, e.RutinaDia.Rutina.SocioId })
            .ToListAsync();
        if (prescripciones.Count == 0) return resultado;

        // Series de las sesiones de cada prescripción (las más recientes alcanzan para evaluar la regla).
        var ids = prescripciones.Select(p => p.Prescripcion.Id).ToList();
        var desde = reloj.Hoy.AddDays(-120);
        var series = await db.RegistrosSeries.AsNoTracking()
            .Where(r => r.RutinaEjercicioId != null && ids.Contains(r.RutinaEjercicioId.Value) && r.Sesion.Fecha >= desde)
            .Select(r => new { RutinaEjercicioId = r.RutinaEjercicioId!.Value, r.SesionId, r.Sesion.Fecha, r.Sesion.FechaRegistro, r.NumeroSerie, r.Repeticiones, r.Segundos, r.Peso })
            .ToListAsync();
        var porPrescripcion = series.ToLookup(s => s.RutinaEjercicioId);

        foreach (var item in prescripciones)
        {
            var p = item.Prescripcion;
            // El profesor ya decidió el peso después de la última sesión: se vuelve a evaluar cuando entrene con ese.
            if (p.FechaPesoSugerido is { } cambio && porPrescripcion[p.Id].All(s => s.FechaRegistro < cambio)) continue;

            var sesiones = porPrescripcion[p.Id]
                .GroupBy(s => new { s.SesionId, s.Fecha })
                .OrderByDescending(g => g.Key.Fecha).ThenByDescending(g => g.Key.SesionId)
                .Take(_sesionesParaSubir)
                .Select(g => (IReadOnlyList<ProgresionCarga.SerieHecha>)g.OrderBy(s => s.NumeroSerie)
                    .Select(s => new ProgresionCarga.SerieHecha(s.Repeticiones, s.Segundos, s.Peso)).ToList())
                .ToList();
            var peso = ProgresionCarga.PesoParaSubir(p, sesiones, _sesionesParaSubir);
            if (peso is null) continue;

            if (!resultado.TryGetValue(item.SocioId, out var lista)) resultado[item.SocioId] = lista = [];
            lista.Add(new SugerenciaCargaDto(p.Id, p.EjercicioId, p.Ejercicio.Nombre,
                ProgresionCarga.Mensaje(p, p.Ejercicio.Nombre, peso.Value, _sesionesParaSubir),
                peso.Value, p.PesoSugerido, ProgresionCarga.PesoPropuesto(peso.Value)));
        }
        return resultado;
    }

    private async Task<Rutina?> RutinaActivaAsync(int socioId) =>
        await db.Rutinas.AsNoTracking()
            .Include(r => r.Profesor)
            .Include(r => r.Dias).ThenInclude(d => d.Ejercicios).ThenInclude(e => e.Ejercicio)
            .AsSplitQuery()
            .FirstOrDefaultAsync(r => r.SocioId == socioId && r.Estado == EstadoRutina.Activa);
}
