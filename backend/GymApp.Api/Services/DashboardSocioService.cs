using GymApp.Api.Data;
using GymApp.Api.DTOs;
using GymApp.Api.Services.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GymApp.Api.Services;

/// <summary>Dashboard personal del socio y sus objetivos.</summary>
public interface IDashboardSocioService
{
    Task<DashboardSocioDto> ObtenerAsync();
    Task<ObjetivosDto> ObtenerObjetivosAsync();
    Task<ObjetivosDto> GuardarObjetivosAsync(GuardarObjetivosRequest request);
}

public class DashboardSocioService(
    AppDbContext db,
    ISocioService socios,
    IObjetivoService objetivos,
    IAptitudService aptitud,
    IUsuarioActual usuarioActual,
    IReloj reloj,
    IOptions<GimnasioOptions> gimnasio) : IDashboardSocioService
{
    private readonly GimnasioOptions _op = gimnasio.Value;

    private async Task<int> SocioActualAsync() => await socios.ObtenerIdPorUsuarioAsync(usuarioActual.IdRequerido);

    public async Task<DashboardSocioDto> ObtenerAsync()
    {
        var socioId = await SocioActualAsync();
        var hoy = reloj.Hoy;
        var inicioMes = new DateOnly(hoy.Year, hoy.Month, 1);
        var inicioMesAnterior = inicioMes.AddMonths(-1);

        var diasMes = await objetivos.DiasEntrenadosAsync(socioId, inicioMes, hoy);
        // El mes anterior se compara hasta el mismo día, para que sea justo a mitad de mes.
        var finComparable = inicioMesAnterior.AddDays(Math.Min(hoy.Day, DateTime.DaysInMonth(inicioMesAnterior.Year, inicioMesAnterior.Month)) - 1);
        var diasMesAnterior = await objetivos.DiasEntrenadosAsync(socioId, inicioMesAnterior, finComparable);

        // Minutos en el gimnasio este mes, según la entrada y la salida de cada visita.
        var maximo = TimeSpan.FromHours(Math.Max(1, _op.HorasMaximasEstadia));
        var sinSalida = TimeSpan.FromMinutes(_op.MinutosVisitaSinSalida);
        var desdeUtc = reloj.InicioDelDiaUtc(inicioMes);
        var ahora = reloj.AhoraUtc;
        var visitas = await db.Asistencias.AsNoTracking()
            .Where(a => a.SocioId == socioId && a.FechaEntrada >= desdeUtc)
            .Select(a => new { a.FechaEntrada, a.FechaSalida, a.SalidaAutomatica })
            .ToListAsync();
        var duracion = visitas.Aggregate(TimeSpan.Zero, (total, v) =>
        {
            var d = v.SalidaAutomatica ? sinSalida : (v.FechaSalida ?? ahora) - v.FechaEntrada;
            return total + (d < TimeSpan.Zero ? TimeSpan.Zero : d > maximo ? maximo : d);
        });

        // Peso: el último cargado, comparado con el de hace al menos 4 semanas.
        var pesos = await db.MedicionesCorporales.AsNoTracking()
            .Where(m => m.SocioId == socioId && m.Peso != null)
            .OrderByDescending(m => m.Fecha)
            .Select(m => new { m.Fecha, Peso = m.Peso!.Value })
            .Take(60)
            .ToListAsync();
        PesoResumenDto? peso = null;
        if (pesos.Count > 0)
        {
            var actual = pesos[0];
            var anterior = pesos.FirstOrDefault(p => p.Fecha <= actual.Fecha.AddDays(-28));
            peso = new PesoResumenDto(actual.Peso, actual.Fecha, anterior is null ? null : actual.Peso - anterior.Peso, anterior?.Fecha);
        }

        // Calorías: estimación MET × kg × horas.
        var kg = pesos.Count > 0 ? pesos[0].Peso : _op.PesoReferenciaKg;
        var calorias = (int)Math.Round(_op.MetEntrenamiento * kg * (decimal)duracion.TotalHours);

        return new DashboardSocioDto(
            diasMes.Count,
            diasMesAnterior.Count,
            diasMes.Order().ToList(),
            (int)Math.Round(duracion.TotalMinutes),
            calorias,
            pesos.Count == 0,
            peso,
            await aptitud.SituacionAsync(socioId),
            await objetivos.ObtenerAsync(socioId));
    }

    public async Task<ObjetivosDto> ObtenerObjetivosAsync() => await objetivos.ObtenerAsync(await SocioActualAsync());

    public async Task<ObjetivosDto> GuardarObjetivosAsync(GuardarObjetivosRequest request) =>
        await objetivos.GuardarAsync(await SocioActualAsync(), request);
}
