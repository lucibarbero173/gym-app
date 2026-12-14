using GymApp.Api.Data;
using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GymApp.Api.Services;

/// <summary>
/// Puntos, medallas, desafíos, rachas y ranking. Lo que se gana se acredita procesando la actividad del socio
/// (asistencias, entrenamientos, metas): es idempotente, así que se puede procesar cuantas veces haga falta.
/// </summary>
public interface IGamificacionService
{
    /// <summary>Acredita lo que el socio ganó y todavía no tiene. Nunca tira excepción: un error acá no puede frenar un ingreso.</summary>
    Task ProcesarSocioAsync(int socioId);

    /// <summary>Procesa a todos los socios con actividad (lo corre el proceso diario).</summary>
    Task<int> ProcesarTodosAsync();

    Task<ResumenGamificacionDto> MiResumenAsync();
    Task<IReadOnlyList<MedallaProgresoDto>> MisMedallasAsync();
    Task<RankingDto> RankingAsync(int? anio, int? mes);
    Task<RankingDto> ParticiparRankingAsync(bool ocultar);
    Task<IReadOnlyList<DesafioSocioDto>> MisDesafiosAsync();
    Task<PaginaDto<MovimientoPuntosDto>> MisMovimientosAsync(int pagina, int tamanio);
    Task<PremiosSocioDto> PremiosAsync();
    Task<IReadOnlyList<CanjeDto>> MisCanjesAsync();
    Task<CanjeDto> PedirCanjeAsync(int premioId);
    Task<CanjeDto> CancelarMiCanjeAsync(int canjeId);

    /// <summary>Para la ficha: con puntos (admin) o solo racha y medallas (profesor).</summary>
    Task<GamificacionSocioDto> DeSocioAsync(int socioId, bool incluirPuntos);
}

public class GamificacionService(
    AppDbContext db,
    ISocioService socios,
    IUsuarioActual usuarioActual,
    INotificacionService notificaciones,
    IHistorialService historial,
    IReloj reloj,
    IOptions<GamificacionOptions> opciones,
    ILogger<GamificacionService> logger) : IGamificacionService
{
    private readonly GamificacionOptions _op = opciones.Value;

    /// <summary>Las medallas y desafíos ganados hace más de estos días se acreditan sin avisar (por ejemplo, al procesar la historia).</summary>
    private const int DiasParaAvisar = 7;

    private async Task<int> SocioActualAsync() => await socios.ObtenerIdPorUsuarioAsync(usuarioActual.IdRequerido);

    // ---------- Actividad del socio ----------

    /// <summary>Lo que se necesita para calcular puntos, rachas, medallas y desafíos de un socio.</summary>
    private sealed record Actividad(
        int SocioId,
        Guid UsuarioId,
        DateOnly Inscripcion,
        List<DateOnly> DiasVisita,
        List<DateOnly> DiasEntreno,
        List<DateOnly> MetasPeso,
        int MetaDias,
        bool MetaPropia);

    private async Task<Actividad?> ActividadAsync(int socioId)
    {
        var socio = await db.Socios.AsNoTracking().Where(s => s.Id == socioId)
            .Select(s => new { s.Id, s.UsuarioId, s.FechaInscripcion })
            .FirstOrDefaultAsync();
        if (socio is null) return null;

        var entradas = await db.Asistencias.AsNoTracking().Where(a => a.SocioId == socioId)
            .Select(a => a.FechaEntrada).ToListAsync();
        var diasVisita = entradas.Select(e => DateOnly.FromDateTime(reloj.ALocal(e))).Distinct().Order().ToList();
        var visitas = diasVisita.ToHashSet();

        // El entrenamiento suma solo si lo registró un día que vino: así no se suman puntos sin pasar por el gimnasio.
        var sesiones = await db.SesionesEntrenamiento.AsNoTracking().Where(s => s.SocioId == socioId)
            .Select(s => s.Fecha).Distinct().ToListAsync();
        var diasEntreno = sesiones.Where(visitas.Contains).Order().ToList();

        var objetivos = await db.ObjetivosSocios.AsNoTracking().Where(o => o.SocioId == socioId).ToListAsync();
        var metasPeso = objetivos
            .Where(o => o.Tipo == TipoObjetivo.PesoCorporal && o.FechaAlcanzado != null)
            .GroupBy(o => o.Valor) // la misma meta alcanzada varias veces cuenta una
            .Select(g => g.Min(o => o.FechaAlcanzado!.Value))
            .Order().ToList();
        var metaDias = objetivos.FirstOrDefault(o => o.Tipo == TipoObjetivo.DiasPorSemana && o.Activo);

        return new Actividad(socio.Id, socio.UsuarioId, DateOnly.FromDateTime(reloj.ALocal(socio.FechaInscripcion)),
            diasVisita, diasEntreno, metasPeso,
            metaDias is null ? _op.DiasSemanaRacha : (int)metaDias.Valor, metaDias is not null);
    }

    private static DateOnly InicioSemana(DateOnly d) => d.AddDays(-(((int)d.DayOfWeek + 6) % 7));

    /// <summary>
    /// Semanas (lunes a domingo) seguidas con la meta de días cumplida. La semana en curso suma si ya la cumplió;
    /// si todavía no, no corta la racha (le queda tiempo).
    /// </summary>
    private static RachaDto Racha(Actividad a, DateOnly hoy)
    {
        var porSemana = a.DiasVisita.GroupBy(InicioSemana).ToDictionary(g => g.Key, g => g.Count());
        bool Cumplida(DateOnly semana) => porSemana.GetValueOrDefault(semana) >= a.MetaDias;

        var estaSemana = InicioSemana(hoy);
        var actual = 0;
        var semana = Cumplida(estaSemana) ? estaSemana : estaSemana.AddDays(-7);
        while (Cumplida(semana)) { actual++; semana = semana.AddDays(-7); }

        var mejor = 0;
        if (a.DiasVisita.Count > 0)
        {
            var seguidas = 0;
            for (var s = InicioSemana(a.DiasVisita[0]); s <= estaSemana; s = s.AddDays(7))
            {
                seguidas = Cumplida(s) ? seguidas + 1 : 0;
                mejor = Math.Max(mejor, seguidas);
            }
        }
        return new RachaDto(actual, mejor, a.MetaDias, porSemana.GetValueOrDefault(estaSemana), a.MetaPropia);
    }

    /// <summary>Día en que la racha llegó por primera vez a N semanas (el día que cumplió la meta de esa semana).</summary>
    private static DateOnly? RachaAlcanzada(Actividad a, int semanas, DateOnly hoy)
    {
        if (a.DiasVisita.Count == 0) return null;
        var porSemana = a.DiasVisita.GroupBy(InicioSemana).ToDictionary(g => g.Key, g => g.Order().ToList());
        var seguidas = 0;
        for (var s = InicioSemana(a.DiasVisita[0]); s <= InicioSemana(hoy); s = s.AddDays(7))
        {
            var dias = porSemana.GetValueOrDefault(s);
            seguidas = dias is not null && dias.Count >= a.MetaDias ? seguidas + 1 : 0;
            if (seguidas == semanas) return dias![a.MetaDias - 1];
        }
        return null;
    }

    private static string Periodo(DateOnly d) => $"{d.Year:D4}-{d.Month:D2}";

    /// <summary>Cuándo ganó la medalla (por período) según su actividad. Para la mensual puede haber varias.</summary>
    private static IEnumerable<(string Periodo, DateOnly Fecha)> Logradas(Medalla m, Actividad a, DateOnly hoy)
    {
        switch (m.Tipo)
        {
            case TipoMedalla.AsistenciasMes:
                foreach (var mes in a.DiasVisita.GroupBy(d => Periodo(d)))
                {
                    var dias = mes.ToList();
                    if (dias.Count >= m.Umbral) yield return (mes.Key, dias[m.Umbral - 1]);
                }
                break;
            case TipoMedalla.VisitasTotales:
                if (a.DiasVisita.Count >= m.Umbral) yield return ("", a.DiasVisita[m.Umbral - 1]);
                break;
            case TipoMedalla.MetasPeso:
                if (a.MetasPeso.Count >= m.Umbral) yield return ("", a.MetasPeso[m.Umbral - 1]);
                break;
            case TipoMedalla.RachaSemanas:
                if (RachaAlcanzada(a, m.Umbral, hoy) is { } fecha) yield return ("", fecha);
                break;
            case TipoMedalla.Antiguedad:
                var cumple = a.Inscripcion.AddMonths(m.Umbral);
                if (cumple <= hoy) yield return ("", cumple);
                break;
        }
    }

    /// <summary>Cuánto lleva hacia la medalla (para la barra de progreso).</summary>
    private static int Progreso(Medalla m, Actividad a, RachaDto racha, DateOnly hoy) => m.Tipo switch
    {
        TipoMedalla.AsistenciasMes => a.DiasVisita.Count(d => d.Year == hoy.Year && d.Month == hoy.Month),
        TipoMedalla.VisitasTotales => a.DiasVisita.Count,
        TipoMedalla.MetasPeso => a.MetasPeso.Count,
        TipoMedalla.RachaSemanas => racha.Actual,
        TipoMedalla.Antiguedad => Math.Max(0, (hoy.Year - a.Inscripcion.Year) * 12 + hoy.Month - a.Inscripcion.Month - (hoy.Day < a.Inscripcion.Day ? 1 : 0)),
        _ => 0
    };

    private static int ProgresoDesafio(Desafio d, Actividad a, DateOnly hoy)
    {
        var hasta = d.FechaFin < hoy ? d.FechaFin : hoy;
        var dias = d.Tipo == TipoDesafio.Visitas ? a.DiasVisita : a.DiasEntreno;
        return dias.Count(x => x >= d.FechaInicio && x <= hasta);
    }

    // ---------- Procesar ----------

    public async Task ProcesarSocioAsync(int socioId)
    {
        try
        {
            await ProcesarInternoAsync(socioId);
        }
        catch (Exception ex)
        {
            // Dos procesos a la vez pueden chocar con la misma clave: el que llega segundo no hace falta.
            db.ChangeTracker.Clear();
            logger.LogWarning(ex, "No se pudo procesar la gamificación del socio {SocioId}", socioId);
        }
    }

    public async Task<int> ProcesarTodosAsync()
    {
        var ids = await db.Socios.AsNoTracking()
            .Where(s => s.Estado == EstadoSocio.Activo || db.Asistencias.Any(a => a.SocioId == s.Id))
            .Select(s => s.Id).ToListAsync();
        foreach (var id in ids) await ProcesarSocioAsync(id);
        return ids.Count;
    }

    private async Task ProcesarInternoAsync(int socioId)
    {
        var a = await ActividadAsync(socioId);
        if (a is null) return;
        var hoy = reloj.Hoy;
        var ahora = reloj.AhoraUtc;

        var claves = (await db.MovimientosPuntos.Where(m => m.SocioId == socioId).Select(m => m.Clave).ToListAsync()).ToHashSet();
        void Acreditar(DateOnly fecha, int puntos, TipoMovimientoPuntos tipo, string descripcion, string clave)
        {
            if (!claves.Add(clave) || puntos == 0) return;
            db.MovimientosPuntos.Add(new MovimientoPuntos
            {
                SocioId = socioId, Fecha = fecha, Puntos = puntos, Tipo = tipo, Descripcion = descripcion, Clave = clave, FechaRegistro = ahora
            });
        }

        foreach (var d in a.DiasVisita)
            Acreditar(d, _op.PuntosAsistencia, TipoMovimientoPuntos.Asistencia, "Visita al gimnasio", $"asis:{d:yyyy-MM-dd}");
        foreach (var d in a.DiasEntreno)
            Acreditar(d, _op.PuntosEntrenamiento, TipoMovimientoPuntos.Entrenamiento, "Entrenamiento registrado", $"entreno:{d:yyyy-MM-dd}");

        var avisos = new List<NuevaNotificacion>();

        var ganadas = (await db.MedallasSocios.Where(m => m.SocioId == socioId).Select(m => new { m.MedallaId, m.Periodo }).ToListAsync())
            .Select(m => (m.MedallaId, m.Periodo)).ToHashSet();
        foreach (var medalla in await db.Medallas.AsNoTracking().Where(m => m.Activa).ToListAsync())
        {
            foreach (var (periodo, fecha) in Logradas(medalla, a, hoy))
            {
                if (!ganadas.Add((medalla.Id, periodo))) continue;
                db.MedallasSocios.Add(new MedallaSocio { SocioId = socioId, MedallaId = medalla.Id, Periodo = periodo, Fecha = fecha });
                Acreditar(fecha, medalla.Puntos, TipoMovimientoPuntos.Medalla, $"Medalla: {medalla.Nombre}", $"medalla:{medalla.Id}:{periodo}");
                if (fecha >= hoy.AddDays(-DiasParaAvisar))
                    avisos.Add(new NuevaNotificacion(a.UsuarioId, TipoNotificacion.MedallaGanada, $"¡Ganaste la medalla {medalla.Nombre}!",
                        medalla.Puntos > 0 ? $"{medalla.Descripcion} Sumaste {medalla.Puntos} puntos." : medalla.Descripcion,
                        "/socio/logros", $"Medalla:{medalla.Id}:{periodo}"));
            }
        }

        var cumplidos = (await db.DesafiosCumplidos.Where(c => c.SocioId == socioId).Select(c => c.DesafioId).ToListAsync()).ToHashSet();
        var desafios = await db.Desafios.AsNoTracking().Where(d => d.Activo && d.FechaInicio <= hoy).ToListAsync();
        foreach (var d in desafios.Where(d => !cumplidos.Contains(d.Id)))
        {
            var dias = (d.Tipo == TipoDesafio.Visitas ? a.DiasVisita : a.DiasEntreno)
                .Where(x => x >= d.FechaInicio && x <= d.FechaFin && x <= hoy).ToList();
            if (dias.Count < d.Meta) continue;
            var fecha = dias[d.Meta - 1];
            db.DesafiosCumplidos.Add(new DesafioCumplido { DesafioId = d.Id, SocioId = socioId, Fecha = fecha });
            Acreditar(fecha, d.PuntosPremio, TipoMovimientoPuntos.Desafio, $"Desafío: {d.Nombre}", $"desafio:{d.Id}");
            if (fecha >= hoy.AddDays(-DiasParaAvisar))
                avisos.Add(new NuevaNotificacion(a.UsuarioId, TipoNotificacion.DesafioCumplido, $"¡Cumpliste el desafío {d.Nombre}!",
                    d.PuntosPremio > 0 ? $"Sumaste {d.PuntosPremio} puntos." : "¡Bien ahí!", "/socio/logros", $"Desafio:{d.Id}"));
        }

        if (avisos.Count > 0) await notificaciones.AgregarAsync(avisos);
        if (db.ChangeTracker.HasChanges()) await db.SaveChangesAsync();
    }

    // ---------- Vista del socio ----------

    private async Task<int> SaldoAsync(int socioId) =>
        await db.MovimientosPuntos.Where(m => m.SocioId == socioId).SumAsync(m => (int?)m.Puntos) ?? 0;

    private async Task<int> PuntosDelMesAsync(int socioId, DateOnly hoy)
    {
        var (desde, hasta) = Mes(hoy.Year, hoy.Month);
        return await db.MovimientosPuntos
            .Where(m => m.SocioId == socioId && m.Fecha >= desde && m.Fecha <= hasta
                && m.Tipo != TipoMovimientoPuntos.Canje && m.Tipo != TipoMovimientoPuntos.CanjeDevuelto)
            .SumAsync(m => (int?)m.Puntos) ?? 0;
    }

    private static (DateOnly Desde, DateOnly Hasta) Mes(int anio, int mes)
    {
        var desde = new DateOnly(anio, mes, 1);
        return (desde, desde.AddMonths(1).AddDays(-1));
    }

    public async Task<ResumenGamificacionDto> MiResumenAsync()
    {
        var socioId = await SocioActualAsync();
        await ProcesarSocioAsync(socioId);
        var a = (await ActividadAsync(socioId))!;
        var hoy = reloj.Hoy;
        var racha = Racha(a, hoy);

        var medallas = await MedallasConProgresoAsync(socioId, a, racha, hoy);
        // La próxima: de las que todavía no ganó (o la mensual de este mes), la que tiene más avance.
        var proxima = medallas
            .Where(m => m.Tipo == TipoMedalla.AsistenciasMes ? m.Ganada is null || Periodo(m.Ganada.Value) != Periodo(hoy) : m.Ganada is null)
            .Where(m => m.Progreso < m.Umbral)
            .OrderByDescending(m => (double)m.Progreso / m.Umbral).ThenBy(m => m.Umbral)
            .Select(m => new ProximaMedallaDto(m.Id, m.Nombre, m.Descripcion, m.Progreso, m.Umbral))
            .FirstOrDefault();

        var ranking = await RankingInternoAsync(hoy.Year, hoy.Month, socioId);
        var oculto = await db.Socios.Where(s => s.Id == socioId).Select(s => s.OcultarEnRanking).FirstAsync();

        return new ResumenGamificacionDto(
            await SaldoAsync(socioId),
            await PuntosDelMesAsync(socioId, hoy),
            racha,
            ranking.Yo?.Puesto,
            oculto,
            medallas.Count(m => m.Veces > 0),
            proxima,
            await db.Canjes.CountAsync(c => c.SocioId == socioId && c.Estado == EstadoCanje.Pendiente));
    }

    private async Task<List<MedallaProgresoDto>> MedallasConProgresoAsync(int socioId, Actividad a, RachaDto racha, DateOnly hoy)
    {
        var ganadas = await db.MedallasSocios.AsNoTracking().Where(m => m.SocioId == socioId)
            .GroupBy(m => m.MedallaId)
            .Select(g => new { MedallaId = g.Key, Ultima = g.Max(m => m.Fecha), Veces = g.Count() })
            .ToDictionaryAsync(g => g.MedallaId);
        var ganadasIds = ganadas.Keys.ToList();
        var catalogo = await db.Medallas.AsNoTracking().Where(m => m.Activa || ganadasIds.Contains(m.Id)).ToListAsync();

        return catalogo
            .OrderBy(m => m.Tipo).ThenBy(m => m.Umbral)
            .Select(m =>
            {
                var g = ganadas.GetValueOrDefault(m.Id);
                return new MedallaProgresoDto(m.Id, m.Tipo, m.Nombre, m.Descripcion, m.Umbral, m.Puntos,
                    Math.Min(Progreso(m, a, racha, hoy), m.Umbral), g?.Ultima, g?.Veces ?? 0);
            })
            .ToList();
    }

    public async Task<IReadOnlyList<MedallaProgresoDto>> MisMedallasAsync()
    {
        var socioId = await SocioActualAsync();
        await ProcesarSocioAsync(socioId);
        var a = (await ActividadAsync(socioId))!;
        var hoy = reloj.Hoy;
        return await MedallasConProgresoAsync(socioId, a, Racha(a, hoy), hoy);
    }

    public async Task<RankingDto> RankingAsync(int? anio, int? mes)
    {
        var hoy = reloj.Hoy;
        var (a, m) = ValidarMes(anio, mes, hoy);
        int? socioId = usuarioActual.EsRol(Roles.Socio) ? await SocioActualAsync() : null;
        return await RankingInternoAsync(a, m, socioId);
    }

    private static (int Anio, int Mes) ValidarMes(int? anio, int? mes, DateOnly hoy)
    {
        if (anio is null || mes is null) return (hoy.Year, hoy.Month);
        if (mes is < 1 or > 12 || anio is < 2000 or > 2100) throw new ReglaNegocioException("El mes no es válido.");
        if (new DateOnly(anio.Value, mes.Value, 1) > hoy) throw new ReglaNegocioException("Ese mes todavía no empezó.");
        return (anio.Value, mes.Value);
    }

    /// <summary>
    /// Puntos ganados en el mes (sin contar canjes), de los socios activos que no se ocultaron.
    /// Empates comparten el puesto. Los nombres van con la inicial del apellido.
    /// </summary>
    private async Task<RankingDto> RankingInternoAsync(int anio, int mes, int? socioId)
    {
        var (desde, hasta) = Mes(anio, mes);
        var esAdmin = usuarioActual.EsRol(Roles.Administrador);
        var puntos = await db.MovimientosPuntos.AsNoTracking()
            .Where(x => x.Fecha >= desde && x.Fecha <= hasta && x.Puntos > 0
                && x.Tipo != TipoMovimientoPuntos.Canje && x.Tipo != TipoMovimientoPuntos.CanjeDevuelto
                && x.Socio.Estado == EstadoSocio.Activo && !x.Socio.OcultarEnRanking)
            .GroupBy(x => new { x.SocioId, x.Socio.Nombre, x.Socio.Apellido })
            .Select(g => new { g.Key.SocioId, g.Key.Nombre, g.Key.Apellido, Puntos = g.Sum(x => x.Puntos) })
            .ToListAsync();

        var ordenados = puntos.OrderByDescending(p => p.Puntos).ThenBy(p => p.Nombre).ThenBy(p => p.Apellido).ToList();
        var filas = new List<FilaRankingDto>();
        for (var i = 0; i < ordenados.Count; i++)
        {
            var p = ordenados[i];
            var puesto = i > 0 && ordenados[i - 1].Puntos == p.Puntos ? filas[i - 1].Puesto : i + 1;
            var nombre = esAdmin ? $"{p.Nombre} {p.Apellido}" : $"{p.Nombre} {(p.Apellido.Length > 0 ? p.Apellido[..1] + "." : "")}";
            filas.Add(new FilaRankingDto(puesto, esAdmin ? p.SocioId : 0, nombre, p.Puntos, p.SocioId == socioId));
        }

        var oculto = socioId is not null && await db.Socios.Where(s => s.Id == socioId).Select(s => s.OcultarEnRanking).FirstAsync();
        var tamanio = esAdmin ? int.MaxValue : _op.TamanioRanking;
        return new RankingDto($"{anio:D4}-{mes:D2}", filas.Take(tamanio).ToList(), filas.FirstOrDefault(f => f.EsVos), oculto);
    }

    public async Task<RankingDto> ParticiparRankingAsync(bool ocultar)
    {
        var socioId = await SocioActualAsync();
        var socio = await db.Socios.FirstAsync(s => s.Id == socioId);
        socio.OcultarEnRanking = ocultar;
        await db.SaveChangesAsync();
        var hoy = reloj.Hoy;
        return await RankingInternoAsync(hoy.Year, hoy.Month, socioId);
    }

    public async Task<IReadOnlyList<DesafioSocioDto>> MisDesafiosAsync()
    {
        var socioId = await SocioActualAsync();
        await ProcesarSocioAsync(socioId);
        var a = (await ActividadAsync(socioId))!;
        var hoy = reloj.Hoy;
        var cumplidos = await db.DesafiosCumplidos.AsNoTracking().Where(c => c.SocioId == socioId)
            .ToDictionaryAsync(c => c.DesafioId, c => c.Fecha);

        // Los que están en curso o por empezar, y los terminados del último mes (o los que cumplió).
        var desde = hoy.AddDays(-30);
        var cumplidosIds = cumplidos.Keys.ToList();
        var desafios = await db.Desafios.AsNoTracking()
            .Where(d => d.Activo && (d.FechaFin >= desde || cumplidosIds.Contains(d.Id)))
            .ToListAsync();

        return desafios
            .Select(d => new DesafioSocioDto(d.Id, d.Nombre, d.Descripcion, d.Tipo, d.Meta,
                d.FechaInicio > hoy ? 0 : Math.Min(ProgresoDesafio(d, a, hoy), d.Meta),
                d.FechaInicio, d.FechaFin, d.PuntosPremio, EstadoDe(d, hoy),
                cumplidos.TryGetValue(d.Id, out var f) ? f : null))
            .OrderBy(d => d.Estado).ThenBy(d => d.FechaFin)
            .ToList();
    }

    internal static EstadoDesafio EstadoDe(Desafio d, DateOnly hoy) =>
        d.FechaInicio > hoy ? EstadoDesafio.Proximo : d.FechaFin < hoy ? EstadoDesafio.Terminado : EstadoDesafio.EnCurso;

    public async Task<PaginaDto<MovimientoPuntosDto>> MisMovimientosAsync(int pagina, int tamanio)
    {
        var socioId = await SocioActualAsync();
        pagina = Math.Max(1, pagina);
        tamanio = Math.Clamp(tamanio, 1, 100);
        var query = db.MovimientosPuntos.AsNoTracking().Where(m => m.SocioId == socioId);
        var total = await query.CountAsync();
        var items = await query.OrderByDescending(m => m.Fecha).ThenByDescending(m => m.Id)
            .Skip((pagina - 1) * tamanio).Take(tamanio)
            .Select(m => new MovimientoPuntosDto(m.Id, m.Fecha, m.Puntos, m.Tipo, m.Descripcion))
            .ToListAsync();
        return new PaginaDto<MovimientoPuntosDto>(items, total, pagina, tamanio);
    }

    // ---------- Premios y canjes del socio ----------

    public async Task<PremiosSocioDto> PremiosAsync()
    {
        var socioId = await SocioActualAsync();
        var premios = await db.Premios.AsNoTracking().Where(p => p.Activo)
            .OrderBy(p => p.CostoPuntos).ThenBy(p => p.Nombre)
            .Select(p => new PremioDto(p.Id, p.Nombre, p.Descripcion, p.CostoPuntos, p.Stock, p.Activo))
            .ToListAsync();
        return new PremiosSocioDto(await SaldoAsync(socioId), premios);
    }

    public async Task<IReadOnlyList<CanjeDto>> MisCanjesAsync()
    {
        var socioId = await SocioActualAsync();
        return await ConsultaCanjes(db.Canjes.Where(c => c.SocioId == socioId).OrderByDescending(c => c.FechaSolicitud).Take(50))
            .ToListAsync();
    }

    internal static IQueryable<CanjeDto> ConsultaCanjes(IQueryable<Canje> query) =>
        query.AsNoTracking().Select(c => new CanjeDto(c.Id, c.SocioId, c.Socio.Nombre + " " + c.Socio.Apellido, c.PremioId, c.Premio.Nombre,
            c.Puntos, c.Estado, c.FechaSolicitud, c.FechaResolucion, c.MotivoCancelacion));

    public async Task<CanjeDto> PedirCanjeAsync(int premioId)
    {
        var socioId = await SocioActualAsync();
        await using var tx = await db.Database.BeginTransactionAsync();
        // Bloquea al socio mientras dura el pedido: dos pedidos a la vez no pueden gastar los mismos puntos.
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM \"Socios\" WHERE \"Id\" = {socioId} FOR UPDATE");

        var socio = await db.Socios.FirstAsync(s => s.Id == socioId);
        if (socio.Estado != EstadoSocio.Activo)
            throw new ReglaNegocioException("Tu cuenta no está activa: acercate a recepción.");
        var premio = await db.Premios.FirstOrDefaultAsync(p => p.Id == premioId && p.Activo)
            ?? throw new NoEncontradoException("Ese premio ya no está disponible.");
        if (premio.Stock is 0)
            throw new ReglaNegocioException("Ese premio se agotó.");
        var saldo = await SaldoAsync(socioId);
        if (saldo < premio.CostoPuntos)
            throw new ReglaNegocioException($"Te faltan {premio.CostoPuntos - saldo} puntos para este premio.");

        if (premio.Stock is not null) premio.Stock--;
        var canje = new Canje
        {
            SocioId = socioId, PremioId = premio.Id, Puntos = premio.CostoPuntos, Estado = EstadoCanje.Pendiente, FechaSolicitud = reloj.AhoraUtc
        };
        db.Canjes.Add(canje);
        await db.SaveChangesAsync();

        db.MovimientosPuntos.Add(new MovimientoPuntos
        {
            SocioId = socioId, Fecha = reloj.Hoy, Puntos = -premio.CostoPuntos, Tipo = TipoMovimientoPuntos.Canje,
            Descripcion = $"Canje: {premio.Nombre}", Clave = $"canje:{canje.Id}", FechaRegistro = reloj.AhoraUtc
        });
        historial.Registrar(nameof(Canje), canje.Id, "Pedido", $"Pidió \"{premio.Nombre}\" por {premio.CostoPuntos} puntos.", socioId);
        var admins = await notificaciones.AdministradoresAsync();
        await notificaciones.AgregarAsync(admins.Select(id => new NuevaNotificacion(id, TipoNotificacion.CanjePedido,
            "Pedido de canje", $"{socio.Nombre} {socio.Apellido} pidió \"{premio.Nombre}\".", "/admin/gamificacion",
            ClaveAvisoCanje(canje.Id), socioId)).ToList());
        await db.SaveChangesAsync();
        await tx.CommitAsync();

        return await ConsultaCanjes(db.Canjes.Where(c => c.Id == canje.Id)).FirstAsync();
    }

    internal static string ClaveAvisoCanje(int canjeId) => $"Canje:{canjeId}";

    public async Task<CanjeDto> CancelarMiCanjeAsync(int canjeId)
    {
        var socioId = await SocioActualAsync();
        var canje = await db.Canjes.Include(c => c.Premio).FirstOrDefaultAsync(c => c.Id == canjeId && c.SocioId == socioId)
            ?? throw new NoEncontradoException("El canje no existe.");
        if (canje.Estado != EstadoCanje.Pendiente)
            throw new ReglaNegocioException("Solo se puede cancelar un canje pendiente.");

        Devolver(db, canje, reloj, null, "Lo canceló el socio.");
        historial.Registrar(nameof(Canje), canje.Id, "Cancelado", $"Canceló el pedido de \"{canje.Premio.Nombre}\". Se devolvieron {canje.Puntos} puntos.", socioId);
        await db.SaveChangesAsync();
        await notificaciones.ResolverAsync(ClaveAvisoCanje(canje.Id));
        return await ConsultaCanjes(db.Canjes.Where(c => c.Id == canje.Id)).FirstAsync();
    }

    /// <summary>Cancela el canje: devuelve los puntos y el stock (no guarda).</summary>
    internal static void Devolver(AppDbContext db, Canje canje, IReloj reloj, Guid? resueltoPor, string motivo)
    {
        canje.Estado = EstadoCanje.Cancelado;
        canje.FechaResolucion = reloj.AhoraUtc;
        canje.ResueltoPorId = resueltoPor;
        canje.MotivoCancelacion = motivo;
        if (canje.Premio.Stock is not null) canje.Premio.Stock++;
        db.MovimientosPuntos.Add(new MovimientoPuntos
        {
            SocioId = canje.SocioId, Fecha = reloj.Hoy, Puntos = canje.Puntos, Tipo = TipoMovimientoPuntos.CanjeDevuelto,
            Descripcion = $"Devolución: {canje.Premio.Nombre}", Clave = $"canje-devuelto:{canje.Id}", FechaRegistro = reloj.AhoraUtc
        });
    }

    // ---------- Fichas ----------

    public async Task<GamificacionSocioDto> DeSocioAsync(int socioId, bool incluirPuntos)
    {
        var a = await ActividadAsync(socioId) ?? throw new NoEncontradoException("El socio no existe.");
        var hoy = reloj.Hoy;
        var medallas = await db.MedallasSocios.AsNoTracking().Where(m => m.SocioId == socioId)
            .GroupBy(m => new { m.MedallaId, m.Medalla.Nombre, m.Medalla.Descripcion })
            .Select(g => new MedallaGanadaDto(g.Key.MedallaId, g.Key.Nombre, g.Key.Descripcion, g.Max(m => m.Fecha), g.Count()))
            .ToListAsync();
        return new GamificacionSocioDto(
            incluirPuntos ? await SaldoAsync(socioId) : null,
            incluirPuntos ? await PuntosDelMesAsync(socioId, hoy) : null,
            Racha(a, hoy),
            medallas.OrderByDescending(m => m.Fecha).ToList());
    }
}
