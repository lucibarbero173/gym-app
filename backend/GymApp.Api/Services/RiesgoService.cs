using System.Globalization;
using GymApp.Api.Data;
using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GymApp.Api.Services;

/// <summary>
/// Puntaje de riesgo de abandono (0 a 100) calculado con reglas, siempre con sus motivos.
/// Se evalúan los socios activos con una cuota vigente o vencida hace poco (los que ya son baja no).
/// </summary>
public interface IRiesgoService
{
    /// <summary>Todos los socios evaluados, de mayor a menor puntaje.</summary>
    Task<IReadOnlyList<RiesgoSocioDto>> CalcularAsync();

    Task<RiesgoSocioDto> CalcularSocioAsync(int socioId);

    /// <summary>
    /// Actualiza <see cref="Socio.RiesgoAltoDesde"/> y devuelve los que pasaron a riesgo alto hoy
    /// (para avisar solo de los nuevos). No guarda: lo hace quien llama.
    /// </summary>
    Task<IReadOnlyList<RiesgoSocioDto>> ActualizarRiesgoAltoAsync();
}

public class RiesgoService(
    AppDbContext db,
    IReloj reloj,
    IOptions<NegocioOptions> negocio,
    IOptions<GimnasioOptions> gimnasio) : IRiesgoService
{
    private readonly NegocioOptions _op = negocio.Value;
    private readonly int _diaLimitePago = gimnasio.Value.DiaLimitePago;
    private static readonly CultureInfo Ar = CultureInfo.GetCultureInfo("es-AR");

    /// <summary>Ventana reciente (4 semanas) y la de comparación (las 8 anteriores).</summary>
    private const int DiasRecientes = 28;
    private const int DiasAnteriores = 56;

    private sealed record DatosSocio(int Id, string Nombre, DateTime FechaInscripcion, DateOnly? RiesgoAltoDesde);
    private sealed record DatosCuota(int SocioId, DateOnly Inicio, DateOnly Vencimiento, decimal Saldo);

    public async Task<IReadOnlyList<RiesgoSocioDto>> CalcularAsync() =>
        (await EvaluarAsync(null)).OrderByDescending(r => r.Puntaje).ThenBy(r => r.Nombre).ToList();

    public async Task<RiesgoSocioDto> CalcularSocioAsync(int socioId)
    {
        var socio = await db.Socios.AsNoTracking().Where(s => s.Id == socioId)
            .Select(s => new { s.Id, s.Nombre, s.Apellido, s.Estado })
            .FirstOrDefaultAsync() ?? throw new NoEncontradoException("El socio no existe.");

        var evaluado = (await EvaluarAsync(socioId)).FirstOrDefault();
        if (evaluado is not null) return evaluado;

        // No entra en la evaluación: inactivo, suspendido o sin cuota reciente (ya cuenta como baja).
        var motivo = socio.Estado != EstadoSocio.Activo
            ? $"No se evalúa: el socio está {socio.Estado.ToString().ToLowerInvariant()}."
            : "No se evalúa: no tiene una cuota vigente ni vencida hace poco.";
        return new RiesgoSocioDto(socio.Id, $"{socio.Nombre} {socio.Apellido}", 0, NivelRiesgo.Bajo, [motivo], null, 0, 0, null);
    }

    public async Task<IReadOnlyList<RiesgoSocioDto>> ActualizarRiesgoAltoAsync()
    {
        var hoy = reloj.Hoy;
        var evaluados = await EvaluarAsync(null);
        var altos = evaluados.Where(r => r.Nivel == NivelRiesgo.Alto).ToDictionary(r => r.SocioId);

        var marcados = await db.Socios.Where(s => s.RiesgoAltoDesde != null || altos.Keys.Contains(s.Id)).ToListAsync();
        var nuevos = new List<RiesgoSocioDto>();
        foreach (var socio in marcados)
        {
            if (altos.TryGetValue(socio.Id, out var r))
            {
                // Los marcados hoy (en esta corrida o en una anterior del mismo día) cuentan como nuevos:
                // así el resumen del día, si se reescribe, los sigue incluyendo.
                if (socio.RiesgoAltoDesde is { } desde && desde != hoy) continue;
                socio.RiesgoAltoDesde = hoy;
                nuevos.Add(r with { RiesgoAltoDesde = hoy });
            }
            else
            {
                socio.RiesgoAltoDesde = null; // bajó de riesgo o dejó de evaluarse
            }
        }
        return nuevos.OrderByDescending(r => r.Puntaje).ToList();
    }

    private async Task<List<RiesgoSocioDto>> EvaluarAsync(int? soloSocioId)
    {
        var hoy = reloj.Hoy;
        var desdeCuota = hoy.AddDays(-_op.DiasParaBaja);

        var socios = await db.Socios.AsNoTracking()
            .Where(s => s.Estado == EstadoSocio.Activo && (soloSocioId == null || s.Id == soloSocioId))
            .Where(s => s.Membresias.Any(m => m.Estado == EstadoMembresia.Activa && m.FechaInicio <= hoy && m.FechaVencimiento >= desdeCuota))
            .Select(s => new DatosSocio(s.Id, s.Nombre + " " + s.Apellido, s.FechaInscripcion, s.RiesgoAltoDesde))
            .ToListAsync();
        if (socios.Count == 0) return [];
        var ids = socios.Select(s => s.Id).ToList();

        var cuotas = (await db.Membresias.AsNoTracking()
                .Where(m => ids.Contains(m.SocioId) && m.Estado == EstadoMembresia.Activa)
                .Select(m => new DatosCuota(m.SocioId, m.FechaInicio, m.FechaVencimiento,
                    m.Precio - (m.Pagos.Where(p => p.Estado == EstadoPago.Pagado).Sum(p => (decimal?)p.Importe) ?? 0)))
                .ToListAsync())
            .ToLookup(c => c.SocioId);

        var desdeVisitas = reloj.InicioDelDiaUtc(hoy.AddDays(-(DiasRecientes + DiasAnteriores) + 1));
        var visitas = (await db.Asistencias.AsNoTracking()
                .Where(a => ids.Contains(a.SocioId) && a.FechaEntrada >= desdeVisitas)
                .Select(a => new { a.SocioId, a.FechaEntrada })
                .ToListAsync())
            .GroupBy(a => a.SocioId)
            .ToDictionary(g => g.Key, g => g.Select(a => DateOnly.FromDateTime(reloj.ALocal(a.FechaEntrada))).ToHashSet());

        var ultimas = await db.Asistencias.AsNoTracking()
            .Where(a => ids.Contains(a.SocioId))
            .GroupBy(a => a.SocioId)
            .Select(g => new { SocioId = g.Key, Ultima = g.Max(a => a.FechaEntrada) })
            .ToDictionaryAsync(x => x.SocioId, x => DateOnly.FromDateTime(reloj.ALocal(x.Ultima)));

        return socios.Select(s => Evaluar(s, cuotas[s.Id].ToList(), visitas.GetValueOrDefault(s.Id) ?? [], ultimas.TryGetValue(s.Id, out var u) ? u : null, hoy)).ToList();
    }

    private RiesgoSocioDto Evaluar(DatosSocio s, List<DatosCuota> cuotas, HashSet<DateOnly> dias, DateOnly? ultima, DateOnly hoy)
    {
        var puntaje = 0;
        var motivos = new List<string>();
        var inscripcion = DateOnly.FromDateTime(reloj.ALocal(s.FechaInscripcion));

        // 1. Días sin venir (desde la última visita, o desde la inscripción si nunca vino).
        var desde = ultima ?? inscripcion;
        var diasSin = hoy.DayNumber - desde.DayNumber;
        if (diasSin > _op.DiasSinVenirRiesgoGrave)
        {
            puntaje += _op.PuntosSinVenirGrave;
            motivos.Add(ultima is null ? $"Nunca vino ({diasSin} días desde que se inscribió)" : $"{diasSin} días sin venir");
        }
        else if (diasSin > _op.DiasSinVenirRiesgo)
        {
            puntaje += _op.PuntosSinVenir;
            motivos.Add(ultima is null ? $"Todavía no vino ({diasSin} días desde que se inscribió)" : $"{diasSin} días sin venir");
        }

        // 2. Caída de la frecuencia: últimas 4 semanas contra el promedio de las 8 anteriores.
        var inicioReciente = hoy.AddDays(-DiasRecientes + 1);
        var inicioAnterior = hoy.AddDays(-(DiasRecientes + DiasAnteriores) + 1);
        var actual = dias.Count(d => d >= inicioReciente) / (DiasRecientes / 7.0);
        // Si se inscribió en el medio de la ventana anterior, se promedia solo el tiempo que fue socio.
        var desdeAnterior = inscripcion > inicioAnterior ? inscripcion : inicioAnterior;
        var diasAnterior = inicioReciente.DayNumber - desdeAnterior.DayNumber;
        var anterior = diasAnterior >= 14 ? dias.Count(d => d >= desdeAnterior && d < inicioReciente) / (diasAnterior / 7.0) : 0;
        if (anterior >= 1 && actual < anterior * (1 - _op.PorcentajeCaidaFrecuencia / 100.0))
        {
            puntaje += _op.PuntosCaidaFrecuencia;
            var caida = (int)Math.Round((1 - actual / anterior) * 100);
            motivos.Add($"Bajó {caida}% su frecuencia ({anterior:0.#} → {actual:0.#} veces por semana)");
        }

        // 3. Cuota vencida sin renovar (si ya tiene la próxima cargada, no cuenta).
        var vigente = cuotas.Any(c => c.Inicio <= hoy && c.Vencimiento >= hoy);
        var futura = cuotas.Any(c => c.Inicio > hoy);
        if (!vigente && !futura && cuotas.Count > 0)
        {
            var vencio = cuotas.Max(c => c.Vencimiento);
            puntaje += _op.PuntosCuotaVencida;
            motivos.Add($"No renovó: la cuota venció el {vencio:dd/MM}");
        }

        // 4. Deuda pasado el límite de pago.
        var deuda = cuotas.Where(c => c.Saldo > 0 && c.Inicio <= hoy && CuotaCalculo.LimitePago(c.Inicio, _diaLimitePago) < hoy).Sum(c => c.Saldo);
        if (deuda > 0)
        {
            puntaje += _op.PuntosDeuda;
            motivos.Add($"Debe {deuda.ToString("C0", Ar)}");
        }

        // 5. Socio nuevo que casi no viene (con al menos 2 semanas de antigüedad para poder medirlo).
        var antiguedad = hoy.DayNumber - inscripcion.DayNumber;
        if (antiguedad >= 14 && antiguedad < _op.DiasSocioNuevo)
        {
            var porSemana = dias.Count(d => d >= inscripcion) / (antiguedad / 7.0);
            if (porSemana < 1)
            {
                puntaje += _op.PuntosNuevoPocaAsistencia;
                motivos.Add($"Socio nuevo que viene poco ({porSemana:0.#} veces por semana)");
            }
        }

        puntaje = Math.Min(100, puntaje);
        var nivel = puntaje >= _op.UmbralRiesgoAlto ? NivelRiesgo.Alto : puntaje >= _op.UmbralRiesgoMedio ? NivelRiesgo.Medio : NivelRiesgo.Bajo;
        return new RiesgoSocioDto(s.Id, s.Nombre, puntaje, nivel, motivos, ultima, Math.Round(actual, 1), Math.Round(anterior, 1), s.RiesgoAltoDesde);
    }
}
