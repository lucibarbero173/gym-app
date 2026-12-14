using GymApp.Api.Data;
using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GymApp.Api.Services;

public interface IAsistenciaService
{
    /// <summary>Cierra las visitas abiertas que superaron el máximo de horas. Devuelve cuántas cerró.</summary>
    Task<int> CerrarVencidasAsync();
    Task<int> ContarAdentroAsync();
    Task<int> ContarDiasUsadosAsync(int membresiaId);
    Task<bool> VinoHoyAsync(int socioId, int membresiaId);

    Task<IReadOnlyList<AsistenciaDto>> ListarAdentroAsync();
    Task<PaginaDto<AsistenciaDto>> ListarAsync(DateOnly? desde, DateOnly? hasta, int? socioId, int pagina, int tamanioPagina);
    Task<IReadOnlyList<IntentoAccesoDto>> ListarIntentosAsync(DateOnly? desde, DateOnly? hasta);
    Task<AsistenciaDto> RegistrarSalidaAsync(long id);
    Task<ConcurrenciaDto> ObtenerConcurrenciaAsync(int semanas);
    Task<MisAsistenciasDto> ListarDeSocioAsync(int socioId);
}

public class AsistenciaService(
    AppDbContext db,
    IAccesoNotificador notificador,
    IReloj reloj,
    IOptions<GimnasioOptions> opciones) : IAsistenciaService
{
    private readonly GimnasioOptions _op = opciones.Value;

    public async Task<int> CerrarVencidasAsync()
    {
        var limite = reloj.AhoraUtc.AddHours(-_op.HorasMaximasEstadia);
        var vencidas = await db.Asistencias.Where(a => a.FechaSalida == null && a.FechaEntrada < limite).ToListAsync();
        if (vencidas.Count == 0) return 0;

        foreach (var a in vencidas)
        {
            a.FechaSalida = a.FechaEntrada.AddHours(_op.HorasMaximasEstadia);
            a.SalidaAutomatica = true;
        }
        await db.SaveChangesAsync();
        await notificador.OcupacionAsync(await ContarAdentroAsync());
        return vencidas.Count;
    }

    public Task<int> ContarAdentroAsync() => db.Asistencias.CountAsync(a => a.FechaSalida == null);

    public async Task<int> ContarDiasUsadosAsync(int membresiaId)
    {
        var entradas = await db.Asistencias.Where(a => a.MembresiaId == membresiaId).Select(a => a.FechaEntrada).ToListAsync();
        return entradas.Select(e => DateOnly.FromDateTime(reloj.ALocal(e))).Distinct().Count();
    }

    public async Task<bool> VinoHoyAsync(int socioId, int membresiaId)
    {
        var desde = reloj.InicioDelDiaUtc(reloj.Hoy);
        return await db.Asistencias.AnyAsync(a => a.SocioId == socioId && a.MembresiaId == membresiaId && a.FechaEntrada >= desde);
    }

    public async Task<IReadOnlyList<AsistenciaDto>> ListarAdentroAsync()
    {
        await CerrarVencidasAsync();
        return await Proyectar(db.Asistencias.Where(a => a.FechaSalida == null).OrderByDescending(a => a.FechaEntrada));
    }

    public async Task<PaginaDto<AsistenciaDto>> ListarAsync(DateOnly? desde, DateOnly? hasta, int? socioId, int pagina, int tamanioPagina)
    {
        pagina = Math.Max(1, pagina);
        tamanioPagina = Math.Clamp(tamanioPagina, 1, 200);
        var query = FiltrarFechas(db.Asistencias, desde, hasta);
        if (socioId is not null) query = query.Where(a => a.SocioId == socioId);

        var total = await query.CountAsync();
        var items = await Proyectar(query.OrderByDescending(a => a.FechaEntrada).Skip((pagina - 1) * tamanioPagina).Take(tamanioPagina));
        return new PaginaDto<AsistenciaDto>(items, total, pagina, tamanioPagina);
    }

    public async Task<IReadOnlyList<IntentoAccesoDto>> ListarIntentosAsync(DateOnly? desde, DateOnly? hasta)
    {
        var d = desde ?? reloj.Hoy.AddDays(-7);
        var h = hasta ?? reloj.Hoy;
        var desdeUtc = reloj.InicioDelDiaUtc(d);
        var hastaUtc = reloj.InicioDelDiaUtc(h.AddDays(1));
        return await db.IntentosAcceso.AsNoTracking()
            .Where(i => i.Fecha >= desdeUtc && i.Fecha < hastaUtc)
            .OrderByDescending(i => i.Fecha)
            .Take(500)
            .Select(i => new IntentoAccesoDto(
                i.Id, i.Fecha, i.Metodo, i.SocioId,
                i.Socio != null ? i.Socio.Nombre + " " + i.Socio.Apellido : null,
                i.DniIngresado, i.Dispositivo != null ? i.Dispositivo.Nombre : null, i.Motivos))
            .ToListAsync();
    }

    public async Task<AsistenciaDto> RegistrarSalidaAsync(long id)
    {
        var asistencia = await db.Asistencias.FirstOrDefaultAsync(a => a.Id == id)
            ?? throw new NoEncontradoException("La asistencia no existe.");
        if (asistencia.FechaSalida is not null)
            throw new ReglaNegocioException("Esta visita ya tiene la salida registrada.");

        asistencia.FechaSalida = reloj.AhoraUtc;
        await db.SaveChangesAsync();
        await notificador.OcupacionAsync(await ContarAdentroAsync());
        return (await Proyectar(db.Asistencias.Where(a => a.Id == id))).First();
    }

    public async Task<ConcurrenciaDto> ObtenerConcurrenciaAsync(int semanas)
    {
        semanas = Math.Clamp(semanas, 1, 26);
        var desde = reloj.InicioDelDiaUtc(reloj.Hoy.AddDays(-7 * semanas + 1));
        var entradas = await db.Asistencias.Where(a => a.FechaEntrada >= desde).Select(a => a.FechaEntrada).ToListAsync();

        var celdas = entradas
            .Select(reloj.ALocal)
            .GroupBy(l => (Dia: ((int)l.DayOfWeek + 6) % 7, l.Hour)) // 0 = lunes
            .Select(g => new CeldaConcurrenciaDto(g.Key.Dia, g.Key.Hour, Math.Round(g.Count() / (double)semanas, 1)))
            .OrderBy(c => c.DiaSemana).ThenBy(c => c.Hora)
            .ToList();
        return new ConcurrenciaDto(semanas, celdas);
    }

    public async Task<MisAsistenciasDto> ListarDeSocioAsync(int socioId)
    {
        await CerrarVencidasAsync();
        var hoy = reloj.Hoy;
        var inicioMes = reloj.InicioDelDiaUtc(new DateOnly(hoy.Year, hoy.Month, 1));
        var visitasMes = await db.Asistencias.CountAsync(a => a.SocioId == socioId && a.FechaEntrada >= inicioMes);

        var vigente = await db.Membresias
            .Where(m => m.SocioId == socioId && m.Estado == EstadoMembresia.Activa && m.FechaInicio <= hoy && m.FechaVencimiento >= hoy)
            .Select(m => new { m.Id, m.Plan.CantidadAccesos })
            .FirstOrDefaultAsync();
        int? usados = vigente?.CantidadAccesos is null ? null : await ContarDiasUsadosAsync(vigente.Id);

        var items = await Proyectar(db.Asistencias.Where(a => a.SocioId == socioId).OrderByDescending(a => a.FechaEntrada).Take(60));
        return new MisAsistenciasDto(visitasMes, usados, vigente?.CantidadAccesos, items);
    }

    private IQueryable<Asistencia> FiltrarFechas(IQueryable<Asistencia> query, DateOnly? desde, DateOnly? hasta)
    {
        if (desde is not null) { var d = reloj.InicioDelDiaUtc(desde.Value); query = query.Where(a => a.FechaEntrada >= d); }
        if (hasta is not null) { var h = reloj.InicioDelDiaUtc(hasta.Value.AddDays(1)); query = query.Where(a => a.FechaEntrada < h); }
        return query;
    }

    private async Task<List<AsistenciaDto>> Proyectar(IQueryable<Asistencia> query)
    {
        var ahora = reloj.AhoraUtc;
        var filas = await query.AsNoTracking().Select(a => new
        {
            a.Id, a.SocioId, Nombre = a.Socio.Nombre + " " + a.Socio.Apellido, a.Socio.Dni,
            a.FechaEntrada, a.FechaSalida, a.SalidaAutomatica, a.Metodo,
            Dispositivo = a.Dispositivo != null ? a.Dispositivo.Nombre : null
        }).ToListAsync();

        return filas.Select(f => new AsistenciaDto(
            f.Id, f.SocioId, f.Nombre, f.Dni, f.FechaEntrada, f.FechaSalida, f.SalidaAutomatica, f.Metodo, f.Dispositivo,
            (int)((f.FechaSalida ?? ahora) - f.FechaEntrada).TotalMinutes)).ToList();
    }
}
