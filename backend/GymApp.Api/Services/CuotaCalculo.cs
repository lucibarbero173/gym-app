using GymApp.Api.DTOs;
using GymApp.Api.Models;

namespace GymApp.Api.Services;

/// <summary>Reglas para calcular la situación de una cuota (membresía).</summary>
public static class CuotaCalculo
{
    public static SituacionCuota Situacion(EstadoMembresia estado, DateOnly inicio, DateOnly vencimiento, DateOnly hoy, int diasAviso)
    {
        if (estado == EstadoMembresia.Cancelada) return SituacionCuota.Cancelada;
        if (vencimiento < hoy) return SituacionCuota.Vencida;
        if (inicio > hoy) return SituacionCuota.Futura;
        if (vencimiento.DayNumber - hoy.DayNumber <= diasAviso) return SituacionCuota.PorVencer;
        return SituacionCuota.Vigente;
    }

    /// <summary>
    /// La cuota que representa al socio hoy: la que está en curso; si no hay, la próxima que empieza;
    /// si tampoco, la última que venció. Null si no tiene ninguna.
    /// </summary>
    public static T? Actual<T>(IEnumerable<T> cuotas, Func<T, DateOnly> inicio, Func<T, DateOnly> vencimiento, DateOnly hoy) where T : class
    {
        var lista = cuotas.ToList();
        return lista.Where(m => inicio(m) <= hoy && vencimiento(m) >= hoy).OrderBy(inicio).FirstOrDefault()
            ?? lista.Where(m => inicio(m) > hoy).OrderBy(inicio).FirstOrDefault()
            ?? lista.OrderByDescending(vencimiento).FirstOrDefault();
    }

    /// <summary>Días que faltan para el vencimiento (0 = vence hoy; negativo = ya venció).</summary>
    public static int DiasRestantes(DateOnly vencimiento, DateOnly hoy) => vencimiento.DayNumber - hoy.DayNumber;

    /// <summary>Último día de vigencia de una membresía que empieza en <paramref name="inicio"/>.</summary>
    public static DateOnly Vencimiento(DateOnly inicio, int duracionDias) => inicio.AddDays(duracionDias - 1);

    /// <summary>
    /// Hasta cuándo se puede pagar una cuota sin que se bloquee el acceso: el día límite del mes en que empieza;
    /// si empieza después de ese día, el mismo día de inicio.
    /// </summary>
    public static DateOnly LimitePago(DateOnly inicio, int diaLimite)
    {
        var dia = Math.Min(diaLimite, DateTime.DaysInMonth(inicio.Year, inicio.Month));
        var limite = new DateOnly(inicio.Year, inicio.Month, dia);
        return limite < inicio ? inicio : limite;
    }
}
