using System.Globalization;
using GymApp.Api.Data;
using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GymApp.Api.Services;

public interface IAccesoService
{
    Task<ResultadoAccesoDto> IngresarPorQrAsync(string token);
    Task<ResultadoAccesoDto> IngresarPorDniAsync(string dni);
    Task<ResultadoAccesoDto> IngresoManualAsync(int socioId, string motivo);

    /// <summary>Si el socio puede entrar hoy y por qué no (sin registrar nada).</summary>
    Task<EvaluacionAccesoDto> EvaluarAsync(int socioId);

    Task<OcupacionDto> ObtenerOcupacionAsync();
}

/// <summary>
/// Reglas de ingreso. Bloquean: socio suspendido o inactivo, sin membresía vigente, cuota impaga después
/// del día límite, accesos del plan agotados y apto físico vencido. No bloquean (solo avisan): apto no
/// cargado, cuota impaga dentro del plazo y cuota por vencer.
/// Si el socio ya está adentro, el escaneo registra la salida.
/// </summary>
public class AccesoService(
    AppDbContext db,
    IQrTokenService qr,
    IAsistenciaService asistencias,
    IAccesoNotificador notificador,
    IHistorialService historial,
    IUsuarioActual usuarioActual,
    IReloj reloj,
    IOptions<GimnasioOptions> opciones) : IAccesoService
{
    private static readonly CultureInfo Ar = CultureInfo.GetCultureInfo("es-AR");
    private readonly GimnasioOptions _op = opciones.Value;

    public async Task<ResultadoAccesoDto> IngresarPorQrAsync(string token)
    {
        var (socioId, error) = qr.ValidarYConsumir(token);
        if (socioId is null)
            return await RechazarAsync(MetodoAcceso.QR, null, null, [error!]);

        var socio = await db.Socios.FirstOrDefaultAsync(s => s.Id == socioId);
        if (socio is null)
            return await RechazarAsync(MetodoAcceso.QR, null, null, ["Código QR no válido."]);

        return await ProcesarAsync(socio, MetodoAcceso.QR, null);
    }

    public async Task<ResultadoAccesoDto> IngresarPorDniAsync(string dni)
    {
        dni = dni.Trim();
        var socio = await db.Socios.FirstOrDefaultAsync(s => s.Dni == dni);
        if (socio is null)
            return await RechazarAsync(MetodoAcceso.DNI, null, dni, ["No encontramos un socio con ese DNI. Acercate a recepción."]);

        return await ProcesarAsync(socio, MetodoAcceso.DNI, dni);
    }

    public async Task<ResultadoAccesoDto> IngresoManualAsync(int socioId, string motivo)
    {
        var socio = await db.Socios.FirstOrDefaultAsync(s => s.Id == socioId)
            ?? throw new NoEncontradoException("El socio no existe.");

        await asistencias.CerrarVencidasAsync();
        if (await db.Asistencias.AnyAsync(a => a.SocioId == socioId && a.FechaSalida == null))
            throw new ReglaNegocioException("El socio ya está adentro.");

        // El ingreso manual no aplica las reglas: queda registrado quién lo autorizó y por qué.
        var evaluacion = await EvaluarInternoAsync(socio);
        var asistencia = new Asistencia
        {
            SocioId = socio.Id,
            MembresiaId = evaluacion.MembresiaId,
            FechaEntrada = reloj.AhoraUtc,
            Metodo = MetodoAcceso.Manual,
            RegistradoPorId = usuarioActual.Id
        };
        db.Asistencias.Add(asistencia);
        await db.SaveChangesAsync();

        var detalle = $"Ingreso manual autorizado. Motivo: {motivo.Trim()}";
        if (!evaluacion.Dto.Permitido) detalle += $" (el sistema lo hubiera rechazado: {string.Join("; ", evaluacion.Dto.Motivos)})";
        historial.Registrar(nameof(Asistencia), asistencia.Id, "IngresoManual", detalle, socio.Id);
        await db.SaveChangesAsync();

        return await NotificarAsync(new ResultadoAccesoDto(
            TipoResultadoAcceso.Entrada, true, Nombre(socio), [], evaluacion.Dto.Avisos, evaluacion.Dto, 0));
    }

    public async Task<EvaluacionAccesoDto> EvaluarAsync(int socioId)
    {
        var socio = await db.Socios.AsNoTracking().FirstOrDefaultAsync(s => s.Id == socioId)
            ?? throw new NoEncontradoException("El socio no existe.");
        return (await EvaluarInternoAsync(socio)).Dto;
    }

    public async Task<OcupacionDto> ObtenerOcupacionAsync()
    {
        await asistencias.CerrarVencidasAsync();
        return new OcupacionDto(await asistencias.ContarAdentroAsync(), _op.Capacidad);
    }

    private async Task<ResultadoAccesoDto> ProcesarAsync(Socio socio, MetodoAcceso metodo, string? dni)
    {
        await asistencias.CerrarVencidasAsync();

        // Si ya está adentro, este escaneo es la salida.
        var abierta = await db.Asistencias.FirstOrDefaultAsync(a => a.SocioId == socio.Id && a.FechaSalida == null);
        if (abierta is not null)
        {
            abierta.FechaSalida = reloj.AhoraUtc;
            await db.SaveChangesAsync();
            return await NotificarAsync(new ResultadoAccesoDto(TipoResultadoAcceso.Salida, true, Nombre(socio), [], [], null, 0));
        }

        var evaluacion = await EvaluarInternoAsync(socio);
        if (!evaluacion.Dto.Permitido)
            return await RechazarAsync(metodo, socio, dni, evaluacion.Dto.Motivos, evaluacion.Dto);

        db.Asistencias.Add(new Asistencia
        {
            SocioId = socio.Id,
            MembresiaId = evaluacion.MembresiaId,
            FechaEntrada = reloj.AhoraUtc,
            Metodo = metodo,
            DispositivoId = usuarioActual.DispositivoId,
            RegistradoPorId = usuarioActual.Id
        });
        await db.SaveChangesAsync();

        return await NotificarAsync(new ResultadoAccesoDto(
            TipoResultadoAcceso.Entrada, true, Nombre(socio), [], evaluacion.Dto.Avisos, evaluacion.Dto, 0));
    }

    private async Task<ResultadoAccesoDto> RechazarAsync(
        MetodoAcceso metodo, Socio? socio, string? dni, IReadOnlyList<string> motivos, EvaluacionAccesoDto? evaluacion = null)
    {
        db.IntentosAcceso.Add(new IntentoAcceso
        {
            Fecha = reloj.AhoraUtc,
            Metodo = metodo,
            SocioId = socio?.Id,
            DniIngresado = dni,
            DispositivoId = usuarioActual.DispositivoId,
            Motivos = string.Join(" | ", motivos)
        });
        await db.SaveChangesAsync();

        var adentro = await asistencias.ContarAdentroAsync();
        var resultado = new ResultadoAccesoDto(
            TipoResultadoAcceso.Rechazado, false, socio is null ? null : Nombre(socio), motivos, evaluacion?.Avisos ?? [], evaluacion, adentro);
        await notificador.EventoAsync(resultado);
        return resultado;
    }

    private async Task<ResultadoAccesoDto> NotificarAsync(ResultadoAccesoDto resultado)
    {
        var adentro = await asistencias.ContarAdentroAsync();
        resultado = resultado with { Adentro = adentro };
        await notificador.OcupacionAsync(adentro);
        await notificador.EventoAsync(resultado);
        return resultado;
    }

    private record Evaluacion(EvaluacionAccesoDto Dto, int? MembresiaId);

    private async Task<Evaluacion> EvaluarInternoAsync(Socio socio)
    {
        var hoy = reloj.Hoy;
        var motivos = new List<string>();
        var avisos = new List<string>();

        if (socio.Estado == EstadoSocio.Suspendido) motivos.Add("Tu cuenta está suspendida. Acercate a recepción.");
        if (socio.Estado == EstadoSocio.Inactivo) motivos.Add("Tu cuenta está dada de baja. Acercate a recepción.");

        // Apto físico: vencido bloquea; no cargado solo avisa.
        if (socio.AptoFisicoVencimiento is null)
            avisos.Add("No tenés el apto físico cargado. Traelo a recepción.");
        else if (socio.AptoFisicoVencimiento < hoy)
            motivos.Add($"Tu apto físico venció el {F(socio.AptoFisicoVencimiento.Value)}.");
        else if (socio.AptoFisicoVencimiento.Value.DayNumber - hoy.DayNumber <= _op.DiasAvisoVencimiento)
            avisos.Add($"Tu apto físico vence el {F(socio.AptoFisicoVencimiento.Value)}.");

        var membresias = await db.Membresias.AsNoTracking()
            .Where(m => m.SocioId == socio.Id && m.Estado == EstadoMembresia.Activa && m.FechaInicio <= hoy)
            .Select(m => new
            {
                m.Id, m.FechaInicio, m.FechaVencimiento, m.Precio, PlanNombre = m.Plan.Nombre, m.Plan.CantidadAccesos,
                Pagado = m.Pagos.Where(p => p.Estado == EstadoPago.Pagado).Sum(p => (decimal?)p.Importe) ?? 0
            })
            .ToListAsync();

        var vigente = membresias.Where(m => m.FechaVencimiento >= hoy).OrderBy(m => m.FechaInicio).FirstOrDefault();
        if (vigente is null)
        {
            var ultima = membresias.OrderByDescending(m => m.FechaVencimiento).FirstOrDefault();
            motivos.Add(ultima is null
                ? "No tenés un plan activo. Acercate a recepción."
                : $"Tu cuota venció el {F(ultima.FechaVencimiento)}.");
        }

        // Deuda: cada cuota se puede pagar hasta el día límite del mes en que empieza.
        foreach (var m in membresias.Where(m => m.Precio > m.Pagado))
        {
            var saldo = m.Precio - m.Pagado;
            var limite = FechaLimitePago(m.FechaInicio);
            if (hoy > limite)
                motivos.Add($"Tenés una cuota impaga de {M(saldo)} (vencía el {F(limite)}).");
            else
                avisos.Add($"Recordá pagar {M(saldo)} antes del {F(limite)}.");
        }

        int? usados = null;
        if (vigente is not null)
        {
            var dias = vigente.FechaVencimiento.DayNumber - hoy.DayNumber;
            if (dias <= _op.DiasAvisoVencimiento)
                avisos.Add(dias == 0 ? "Tu cuota vence hoy." : $"Tu cuota vence en {dias} {(dias == 1 ? "día" : "días")}.");

            if (vigente.CantidadAccesos is not null)
            {
                usados = await asistencias.ContarDiasUsadosAsync(vigente.Id);
                var yaVinoHoy = await asistencias.VinoHoyAsync(socio.Id, vigente.Id);
                // Volver el mismo día no descuenta otro acceso.
                if (!yaVinoHoy && usados >= vigente.CantidadAccesos)
                    motivos.Add($"Usaste los {vigente.CantidadAccesos} accesos de tu plan.");
                else if (!yaVinoHoy && vigente.CantidadAccesos - usados <= 2)
                    avisos.Add($"Te quedan {vigente.CantidadAccesos - usados} accesos en este período.");
            }
        }

        var dto = new EvaluacionAccesoDto(
            motivos.Count == 0, motivos, avisos,
            vigente?.PlanNombre, vigente?.FechaVencimiento,
            vigente is null ? null : vigente.FechaVencimiento.DayNumber - hoy.DayNumber,
            usados, vigente?.CantidadAccesos);
        return new Evaluacion(dto, vigente?.Id);
    }

    /// <summary>Día límite del mes de inicio; si la cuota empieza después de ese día, se paga el día que empieza.</summary>
    private DateOnly FechaLimitePago(DateOnly inicio)
    {
        var dia = Math.Min(_op.DiaLimitePago, DateTime.DaysInMonth(inicio.Year, inicio.Month));
        var limite = new DateOnly(inicio.Year, inicio.Month, dia);
        return limite < inicio ? inicio : limite;
    }

    private static string Nombre(Socio s) => $"{s.Nombre} {s.Apellido}";
    private static string F(DateOnly d) => d.ToString("dd/MM/yyyy");
    private static string M(decimal importe) => importe.ToString("C", Ar);
}
