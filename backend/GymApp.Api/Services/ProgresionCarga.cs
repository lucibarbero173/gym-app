using GymApp.Api.Models;

namespace GymApp.Api.Services;

/// <summary>
/// Regla del aviso para subir la carga (sobrecarga progresiva):
/// si en las últimas N sesiones seguidas el socio hizo todas las series indicadas,
/// llegando al tope de repeticiones (o de segundos), y siempre con el mismo peso, se le sugiere aumentar.
/// </summary>
public static class ProgresionCarga
{
    public record SerieHecha(int? Repeticiones, int? Segundos, decimal? Peso);

    /// <param name="sesiones">Series de cada sesión para esta prescripción, de la más reciente a la más vieja.</param>
    /// <returns>El peso con el que viene cumpliendo, o null si no corresponde sugerir.</returns>
    public static decimal? PesoParaSubir(RutinaEjercicio prescripcion, IReadOnlyList<IReadOnlyList<SerieHecha>> sesiones, int sesionesRequeridas)
    {
        if (sesionesRequeridas < 1 || sesiones.Count < sesionesRequeridas) return null;

        var objetivoReps = prescripcion.RepeticionesMax ?? prescripcion.RepeticionesMin;
        var objetivoSegundos = prescripcion.Segundos;
        if (objetivoReps is null && objetivoSegundos is null) return null;

        decimal? peso = null;
        foreach (var series in sesiones.Take(sesionesRequeridas))
        {
            if (series.Count < prescripcion.Series) return null;
            foreach (var s in series.Take(prescripcion.Series))
            {
                // Sin peso (peso corporal) no hay carga que subir.
                if (s.Peso is not > 0) return null;
                peso ??= s.Peso;
                if (s.Peso != peso) return null;

                var cumple = objetivoReps is not null
                    ? s.Repeticiones >= objetivoReps
                    : s.Segundos >= objetivoSegundos;
                if (!cumple) return null;
            }
        }
        return peso;
    }

    /// <summary>El siguiente escalón: 2,5 kg más, o 1 kg más si el peso es chico (mancuernas livianas).</summary>
    public static decimal PesoPropuesto(decimal peso) => peso + (peso < 10 ? 1m : 2.5m);

    public static string Mensaje(RutinaEjercicio p, string ejercicio, decimal peso, int sesiones)
    {
        var objetivo = p.RepeticionesMax ?? p.RepeticionesMin;
        var esquema = objetivo is not null ? $"{p.Series}×{objetivo}" : $"{p.Series}×{p.Segundos} s";
        return $"Completaste {esquema} con {peso:0.##} kg en tus últimas {sesiones} sesiones de {ejercicio}. ¡Probá subir la carga!";
    }
}
