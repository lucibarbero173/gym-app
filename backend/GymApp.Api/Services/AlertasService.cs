using System.Globalization;
using GymApp.Api.Data;
using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GymApp.Api.Services;

/// <summary>
/// Genera las alertas del día como notificaciones internas:
/// al socio (sus avisos), a su profesor (alumnos que no vienen, cumpleaños, subir la carga)
/// y a la administración (un resumen por tipo, con link a la lista filtrada).
/// Es idempotente: cada aviso tiene una clave y no se repite si el proceso corre dos veces.
/// </summary>
public interface IAlertasService
{
    Task<EjecucionAlertasDto> EjecutarAsync(bool manual, CancellationToken ct = default);

    /// <summary>True si la corrida automática de hoy ya terminó bien.</summary>
    Task<bool> YaCorrioHoyAsync(CancellationToken ct = default);

    Task<IReadOnlyList<EjecucionAlertasDto>> UltimasEjecucionesAsync(int cantidad);
}

public class AlertasService(
    AppDbContext db,
    INotificacionService notificaciones,
    IEntrenamientoService entrenamiento,
    IRiesgoService riesgo,
    IReloj reloj,
    IOptions<AlertasOptions> alertas,
    IOptions<GimnasioOptions> gimnasio,
    IGamificacionService gamificacion,
    ILogger<AlertasService> logger) : IAlertasService
{
    private readonly AlertasOptions _op = alertas.Value;
    private readonly int _diaLimitePago = gimnasio.Value.DiaLimitePago;
    private static readonly CultureInfo Ar = CultureInfo.GetCultureInfo("es-AR");

    private sealed record SocioInfo(int Id, Guid UsuarioId, string Nombre, string Apellido)
    {
        public string Completo => $"{Nombre} {Apellido}";
    }

    public async Task<bool> YaCorrioHoyAsync(CancellationToken ct = default)
    {
        var hoy = reloj.Hoy;
        return await db.EjecucionesAlertas.AnyAsync(e => e.Dia == hoy && !e.Manual && e.Fin != null && e.Error == null, ct);
    }

    public async Task<IReadOnlyList<EjecucionAlertasDto>> UltimasEjecucionesAsync(int cantidad) =>
        await db.EjecucionesAlertas.AsNoTracking()
            .OrderByDescending(e => e.Inicio)
            .Take(Math.Clamp(cantidad, 1, 50))
            .Select(e => new EjecucionAlertasDto(e.Id, e.Dia, e.Inicio, e.Fin, e.Manual, e.Generadas, e.Error))
            .ToListAsync();

    public async Task<EjecucionAlertasDto> EjecutarAsync(bool manual, CancellationToken ct = default)
    {
        var ejecucion = new EjecucionAlertas { Dia = reloj.Hoy, Inicio = reloj.AhoraUtc, Manual = manual };
        db.EjecucionesAlertas.Add(ejecucion);
        await db.SaveChangesAsync(ct);

        try
        {
            var nuevas = new List<NuevaNotificacion>();
            var admins = await notificaciones.AdministradoresAsync();

            await CuotasPorVencerAsync(nuevas, admins, ct);
            await PagosAsync(nuevas, admins, ct);
            await SinVenirAsync(nuevas, admins, ct);
            await AptosAsync(nuevas, admins, ct);
            await CumpleaniosAsync(nuevas, admins, ct);
            await SubirCargaAsync(nuevas);
            await RiesgoAsync(nuevas, admins);
            await MantenimientosAsync(nuevas, admins, ct);

            ejecucion.Generadas = await notificaciones.AgregarAsync(nuevas);
            ejecucion.Fin = reloj.AhoraUtc;
            await db.SaveChangesAsync(ct);
            await LimpiarAsync(ct);
            // Medallas que dependen del paso del tiempo (antigüedad) y lo que haya quedado sin acreditar.
            await gamificacion.ProcesarTodosAsync();
            logger.LogInformation("Alertas del {Dia}: {Cantidad} notificaciones nuevas.", ejecucion.Dia, ejecucion.Generadas);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Falló el proceso de alertas del {Dia}.", ejecucion.Dia);
            db.ChangeTracker.Clear();
            await db.EjecucionesAlertas.Where(e => e.Id == ejecucion.Id).ExecuteUpdateAsync(s => s
                .SetProperty(e => e.Fin, reloj.AhoraUtc)
                .SetProperty(e => e.Error, ex.Message.Length > 2000 ? ex.Message[..2000] : ex.Message), ct);
            ejecucion.Error = ex.Message;
            ejecucion.Fin = reloj.AhoraUtc;
        }

        return new EjecucionAlertasDto(ejecucion.Id, ejecucion.Dia, ejecucion.Inicio, ejecucion.Fin, ejecucion.Manual, ejecucion.Generadas, ejecucion.Error);
    }

    // ---------- Cuota por vencer ----------

    private async Task CuotasPorVencerAsync(List<NuevaNotificacion> nuevas, IReadOnlyList<Guid> admins, CancellationToken ct)
    {
        var hoy = reloj.Hoy;
        var hasta = hoy.AddDays(_op.DiasAvisoCuota);
        var cuotas = await db.Membresias.AsNoTracking()
            .Where(m => m.Estado == EstadoMembresia.Activa && m.Socio.Estado == EstadoSocio.Activo
                && m.FechaInicio <= hoy && m.FechaVencimiento >= hoy && m.FechaVencimiento <= hasta)
            // Si ya tiene la renovación cargada, no hace falta avisar.
            .Where(m => !db.Membresias.Any(r => r.SocioId == m.SocioId && r.Estado == EstadoMembresia.Activa && r.FechaInicio > m.FechaVencimiento))
            .Select(m => new { m.Id, m.FechaVencimiento, Plan = m.Plan.Nombre, Socio = new SocioInfo(m.SocioId, m.Socio.UsuarioId, m.Socio.Nombre, m.Socio.Apellido) })
            .ToListAsync(ct);

        foreach (var c in cuotas)
        {
            var dias = c.FechaVencimiento.DayNumber - hoy.DayNumber;
            if (dias != _op.DiasAvisoCuota && dias != 1) continue;
            nuevas.Add(new NuevaNotificacion(c.Socio.UsuarioId, TipoNotificacion.CuotaPorVencer,
                dias == 1 ? "Tu cuota vence mañana" : $"Tu cuota vence en {dias} días",
                $"Tu plan {c.Plan} vence el {F(c.FechaVencimiento)}. Renovalo en recepción para seguir entrenando sin cortes.",
                "/socio", $"CuotaPorVencer:{c.Id}:{dias}", c.Socio.Id));
        }

        if (cuotas.Count > 0)
            Resumen(nuevas, admins, "Cuotas", $"{Cantidad(cuotas.Count, "cuota vence", "cuotas vencen")} esta semana",
                $"Sin renovación cargada: {Nombres(cuotas.Select(c => c.Socio))}.", "/admin/cuotas?f=PorVencer");
    }

    // ---------- Recordatorio de pago ----------

    private async Task PagosAsync(List<NuevaNotificacion> nuevas, IReadOnlyList<Guid> admins, CancellationToken ct)
    {
        var hoy = reloj.Hoy;
        var conSaldo = await db.Membresias.AsNoTracking()
            .Where(m => m.Estado == EstadoMembresia.Activa && m.Socio.Estado == EstadoSocio.Activo && m.FechaInicio <= hoy.AddDays(_op.DiasAvisoPago))
            .Select(m => new
            {
                m.Id, m.FechaInicio, Plan = m.Plan.Nombre,
                Saldo = m.Precio - (m.Pagos.Where(p => p.Estado == EstadoPago.Pagado).Sum(p => (decimal?)p.Importe) ?? 0),
                Socio = new SocioInfo(m.SocioId, m.Socio.UsuarioId, m.Socio.Nombre, m.Socio.Apellido)
            })
            .Where(m => m.Saldo > 0)
            .ToListAsync(ct);

        var vencidos = new List<SocioInfo>();
        foreach (var m in conSaldo)
        {
            var limite = CuotaCalculo.LimitePago(m.FechaInicio, _diaLimitePago);
            var dias = limite.DayNumber - hoy.DayNumber;
            if (dias < 0)
            {
                vencidos.Add(m.Socio);
                continue;
            }
            if (dias != _op.DiasAvisoPago && dias != 0) continue;
            nuevas.Add(new NuevaNotificacion(m.Socio.UsuarioId, TipoNotificacion.RecordatorioPago,
                dias == 0 ? "Hoy es el último día para pagar" : "Recordatorio de pago",
                $"Tenés {Pesos(m.Saldo)} pendientes de tu plan {m.Plan}. Podés pagar hasta el {F(limite)} inclusive; después se bloquea el ingreso.",
                "/socio/pagos", $"Pago:{m.Id}:{dias}", m.Socio.Id));
        }

        var socios = vencidos.DistinctBy(s => s.Id).ToList();
        if (socios.Count > 0)
            Resumen(nuevas, admins, "Deuda", $"{Cantidad(socios.Count, "socio pasó", "socios pasaron")} el límite de pago",
                $"Tienen el ingreso bloqueado hasta que paguen: {Nombres(socios)}.", "/admin/cuotas?f=ConDeuda");
    }

    // ---------- Socios que no vienen ----------

    private async Task SinVenirAsync(List<NuevaNotificacion> nuevas, IReadOnlyList<Guid> admins, CancellationToken ct)
    {
        var hoy = reloj.Hoy;
        // Solo socios activos con la cuota al día en fechas: los que dejaron de pagar son otra alerta.
        var socios = await db.Socios.AsNoTracking()
            .Where(s => s.Estado == EstadoSocio.Activo && s.Membresias.Any(m =>
                m.Estado == EstadoMembresia.Activa && m.FechaInicio <= hoy && m.FechaVencimiento >= hoy))
            .Select(s => new
            {
                Socio = new SocioInfo(s.Id, s.UsuarioId, s.Nombre, s.Apellido),
                s.FechaInscripcion,
                Ultima = db.Asistencias.Where(a => a.SocioId == s.Id).Max(a => (DateTime?)a.FechaEntrada),
                Profe = db.Rutinas.Where(r => r.SocioId == s.Id && r.Estado == EstadoRutina.Activa && r.Profesor.Activo)
                    .Select(r => (Guid?)r.Profesor.UsuarioId).FirstOrDefault()
            })
            .ToListAsync(ct);

        var ausentes = new List<SocioInfo>();
        foreach (var s in socios)
        {
            var desde = DateOnly.FromDateTime(reloj.ALocal(s.Ultima ?? s.FechaInscripcion));
            var dias = hoy.DayNumber - desde.DayNumber;
            if (dias < _op.DiasSinVenir) continue;
            ausentes.Add(s.Socio);

            // La clave lleva la fecha de la última visita: se avisa una vez por cada racha sin venir.
            nuevas.Add(new NuevaNotificacion(s.Socio.UsuarioId, TipoNotificacion.SinVenir,
                "¡Te extrañamos!",
                $"Hace {dias} días que no venís al gimnasio. Volver cuesta menos de lo que parece: te esperamos.",
                "/socio/rutina", $"SinVenir:{desde:yyyy-MM-dd}", s.Socio.Id));
            if (s.Profe is { } profe)
                nuevas.Add(new NuevaNotificacion(profe, TipoNotificacion.SinVenir,
                    $"{s.Socio.Completo} no viene hace {dias} días",
                    s.Ultima is null ? "Todavía no vino desde que se inscribió." : $"Su última visita fue el {F(desde)}.",
                    $"/profesor/alumnos/{s.Socio.Id}", $"SinVenir:{s.Socio.Id}:{desde:yyyy-MM-dd}", s.Socio.Id));
        }

        if (ausentes.Count > 0)
            Resumen(nuevas, admins, "SinVenir", $"{Cantidad(ausentes.Count, "socio no viene", "socios no vienen")} hace {_op.DiasSinVenir} días o más",
                $"Tienen la cuota vigente pero no vienen: {Nombres(ausentes)}.", LinkSocios(ausentes));
    }

    // ---------- Apto físico ----------

    private async Task AptosAsync(List<NuevaNotificacion> nuevas, IReadOnlyList<Guid> admins, CancellationToken ct)
    {
        var hoy = reloj.Hoy;
        var hasta = hoy.AddDays(_op.DiasAvisoApto);
        var aptos = await db.Socios.AsNoTracking()
            .Where(s => s.Estado == EstadoSocio.Activo && s.AptoFisicoVencimiento >= hoy && s.AptoFisicoVencimiento <= hasta)
            .Select(s => new { Socio = new SocioInfo(s.Id, s.UsuarioId, s.Nombre, s.Apellido), Vence = s.AptoFisicoVencimiento!.Value })
            .ToListAsync(ct);

        foreach (var a in aptos)
        {
            var dias = a.Vence.DayNumber - hoy.DayNumber;
            if (dias != _op.DiasAvisoApto && dias != 0) continue;
            nuevas.Add(new NuevaNotificacion(a.Socio.UsuarioId, TipoNotificacion.AptoPorVencer,
                dias == 0 ? "Tu apto físico vence hoy" : $"Tu apto físico vence en {dias} días",
                dias == 0
                    ? "Desde mañana no vas a poder entrar sin un certificado nuevo. Subilo desde Evolución."
                    : $"Vence el {F(a.Vence)}. Pedí turno con tu médico y subí el nuevo desde Evolución.",
                "/socio/evolucion?tab=apto", $"Apto:{a.Vence:yyyy-MM-dd}:{dias}", a.Socio.Id));
        }

        if (aptos.Count > 0)
            Resumen(nuevas, admins, "Aptos", $"{Cantidad(aptos.Count, "apto físico vence", "aptos físicos vencen")} en los próximos {_op.DiasAvisoApto} días",
                $"{Nombres(aptos.Select(a => a.Socio))}. Al vencer, se bloquea el ingreso hasta que haya un certificado nuevo.", LinkSocios(aptos.Select(a => a.Socio)));
    }

    // ---------- Cumpleaños ----------

    private async Task CumpleaniosAsync(List<NuevaNotificacion> nuevas, IReadOnlyList<Guid> admins, CancellationToken ct)
    {
        var hoy = reloj.Hoy;
        // Quien nació un 29 de febrero, en los años no bisiestos lo festeja el 28.
        var incluye29 = hoy.Month == 2 && hoy.Day == 28 && !DateTime.IsLeapYear(hoy.Year);
        var cumplen = await db.Socios.AsNoTracking()
            .Where(s => s.Estado == EstadoSocio.Activo && s.FechaNacimiento != null && s.FechaNacimiento.Value.Month == hoy.Month
                && (s.FechaNacimiento.Value.Day == hoy.Day || (incluye29 && s.FechaNacimiento.Value.Day == 29)))
            .Select(s => new
            {
                Socio = new SocioInfo(s.Id, s.UsuarioId, s.Nombre, s.Apellido),
                Profes = db.Rutinas.Where(r => r.SocioId == s.Id && r.Profesor.Activo).Select(r => r.Profesor.UsuarioId).Distinct().ToList()
            })
            .ToListAsync(ct);

        foreach (var c in cumplen)
        {
            nuevas.Add(new NuevaNotificacion(c.Socio.UsuarioId, TipoNotificacion.Cumpleanios,
                $"¡Feliz cumpleaños, {c.Socio.Nombre}!",
                "Todo el equipo del gimnasio te desea un gran día. ¡A festejarlo con un buen entrenamiento!",
                null, $"Cumple:{hoy.Year}", c.Socio.Id));
            foreach (var profe in c.Profes)
                nuevas.Add(new NuevaNotificacion(profe, TipoNotificacion.Cumpleanios,
                    $"Hoy cumple años {c.Socio.Completo}",
                    "Es uno de tus alumnos. ¡No te olvides de saludar!",
                    $"/profesor/alumnos/{c.Socio.Id}", $"Cumple:{c.Socio.Id}:{hoy.Year}", c.Socio.Id));
        }

        if (cumplen.Count > 0)
            Resumen(nuevas, admins, "Cumpleanios", "Cumpleaños de hoy",
                $"Hoy cumplen años: {Nombres(cumplen.Select(c => c.Socio), 10)}.", LinkSocios(cumplen.Select(c => c.Socio)));
    }

    // ---------- Riesgo de abandono (solo administración) ----------

    /// <summary>Avisa solo de los que pasaron hoy a riesgo alto (no repite a los que ya estaban).</summary>
    private async Task RiesgoAsync(List<NuevaNotificacion> nuevas, IReadOnlyList<Guid> admins)
    {
        var nuevosEnRiesgo = await riesgo.ActualizarRiesgoAltoAsync();
        if (nuevosEnRiesgo.Count == 0) return;
        var detalle = string.Join("; ", nuevosEnRiesgo.Take(5).Select(r => $"{r.Nombre} ({r.Puntaje}): {string.Join(", ", r.Motivos)}"));
        if (nuevosEnRiesgo.Count > 5) detalle += $" y {nuevosEnRiesgo.Count - 5} más";
        var link = nuevosEnRiesgo.Count == 1 ? $"/admin/socios/{nuevosEnRiesgo[0].SocioId}" : "/admin/riesgo";
        Resumen(nuevas, admins, "Riesgo",
            nuevosEnRiesgo.Count == 1 ? "1 socio pasó a riesgo alto de abandono" : $"{nuevosEnRiesgo.Count} socios pasaron a riesgo alto de abandono",
            detalle + ".", link);
    }

    // ---------- Mantenimiento preventivo (solo administración) ----------

    private async Task MantenimientosAsync(List<NuevaNotificacion> nuevas, IReadOnlyList<Guid> admins, CancellationToken ct)
    {
        var hoy = reloj.Hoy;
        var hasta = hoy.AddDays(_op.DiasAvisoMantenimiento);
        var tareas = await db.TareasMantenimiento.AsNoTracking()
            .Where(t => t.Activa && t.Equipo.FechaBaja == null && t.ProximaFecha <= hasta)
            .OrderBy(t => t.ProximaFecha).ThenBy(t => t.Equipo.Nombre)
            .Select(t => new { t.Nombre, t.ProximaFecha, t.EquipoId, Equipo = t.Equipo.Nombre })
            .ToListAsync(ct);
        if (tareas.Count == 0) return;

        var vencidas = tareas.Count(t => t.ProximaFecha < hoy);
        var proximas = tareas.Count - vencidas;
        var titulo = vencidas == 0
            ? Cantidad(proximas, "mantenimiento por vencer", "mantenimientos por vencer")
            : Cantidad(vencidas, "mantenimiento vencido", "mantenimientos vencidos") + (proximas > 0 ? $" y {proximas} por vencer" : "");
        var detalle = string.Join("; ", tareas.Take(5).Select(t => $"{t.Equipo}: {t.Nombre} ({F(t.ProximaFecha)})"));
        if (tareas.Count > 5) detalle += $" y {tareas.Count - 5} más";
        var unSoloEquipo = tareas.Select(t => t.EquipoId).Distinct().Count() == 1;
        Resumen(nuevas, admins, "Mantenimiento", titulo, detalle + ".",
            unSoloEquipo ? $"/admin/equipamiento/{tareas[0].EquipoId}" : "/admin/equipamiento?tab=mantenimiento");
    }

    // ---------- Subir la carga (profesores) ----------

    private async Task SubirCargaAsync(List<NuevaNotificacion> nuevas)
    {
        var rutinas = await db.Rutinas.AsNoTracking()
            .Where(r => r.Estado == EstadoRutina.Activa && r.Profesor.Activo && r.Socio.Estado == EstadoSocio.Activo)
            .Select(r => new { r.SocioId, Nombre = r.Socio.Nombre + " " + r.Socio.Apellido, Profe = r.Profesor.UsuarioId })
            .ToListAsync();
        if (rutinas.Count == 0) return;

        var sugerencias = await entrenamiento.SugerenciasAsync(rutinas.Select(r => r.SocioId).ToList());
        foreach (var r in rutinas)
        foreach (var s in sugerencias.GetValueOrDefault(r.SocioId, []))
        {
            // Una vez por ejercicio y por peso: si sube y vuelve a completar todo, se avisa de nuevo.
            nuevas.Add(new NuevaNotificacion(r.Profe, TipoNotificacion.SubirCarga,
                $"{r.Nombre} está para subir la carga",
                $"Completó todas las series de {s.Ejercicio} con {s.PesoActual:0.##} kg en sus últimas sesiones.",
                $"/profesor/alumnos/{r.SocioId}", $"SubirCarga:{s.RutinaEjercicioId}:{s.PesoActual:0.##}", r.SocioId));
        }
    }

    // ---------- Comunes ----------

    /// <summary>Un resumen por tipo y por día para cada administrador.</summary>
    private void Resumen(List<NuevaNotificacion> nuevas, IReadOnlyList<Guid> admins, string tipo, string titulo, string mensaje, string link)
    {
        var clave = $"Resumen:{tipo}:{reloj.Hoy:yyyy-MM-dd}";
        foreach (var admin in admins)
            nuevas.Add(new NuevaNotificacion(admin, TipoNotificacion.Resumen, titulo, mensaje, link, clave));
    }

    /// <summary>Borra las leídas viejas y, al doble de tiempo, también las no leídas.</summary>
    private async Task LimpiarAsync(CancellationToken ct)
    {
        var ahora = reloj.AhoraUtc;
        var leidas = ahora.AddDays(-_op.DiasRetencion);
        var todas = ahora.AddDays(-2 * _op.DiasRetencion);
        await db.Notificaciones.Where(n => (n.FechaLeida != null && n.FechaLeida < leidas) || n.Fecha < todas).ExecuteDeleteAsync(ct);
        await db.EjecucionesAlertas.Where(e => e.Inicio < todas).ExecuteDeleteAsync(ct);
    }

    private static string Nombres(IEnumerable<SocioInfo> socios, int maximo = 5)
    {
        var lista = socios.DistinctBy(s => s.Id).OrderBy(s => s.Apellido).ThenBy(s => s.Nombre).ToList();
        var texto = string.Join(", ", lista.Take(maximo).Select(s => s.Completo));
        return lista.Count > maximo ? $"{texto} y {lista.Count - maximo} más" : texto;
    }

    /// <summary>Si es uno solo, a su ficha; si son varios, a la lista de socios activos.</summary>
    private static string LinkSocios(IEnumerable<SocioInfo> socios)
    {
        var ids = socios.Select(s => s.Id).Distinct().Take(2).ToList();
        return ids.Count == 1 ? $"/admin/socios/{ids[0]}" : "/admin/socios?estado=Activo";
    }

    private static string Cantidad(int n, string singular, string plural) => n == 1 ? $"1 {singular}" : $"{n} {plural}";
    private static string F(DateOnly d) => d.ToString("dd/MM/yyyy");
    private static string Pesos(decimal importe) => importe.ToString("C", Ar);
}
