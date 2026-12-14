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

    /// <summary>Días que faltan para el vencimiento (0 = vence hoy; negativo = ya venció).</summary>
    public static int DiasRestantes(DateOnly vencimiento, DateOnly hoy) => vencimiento.DayNumber - hoy.DayNumber;

    /// <summary>Último día de vigencia de una membresía que empieza en <paramref name="inicio"/>.</summary>
    public static DateOnly Vencimiento(DateOnly inicio, int duracionDias) => inicio.AddDays(duracionDias - 1);
}
