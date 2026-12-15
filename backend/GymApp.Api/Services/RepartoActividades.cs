namespace GymApp.Api.Services;

/// <summary>Reparte un importe entre actividades respetando la proporción de cada una, sin perder centavos.</summary>
public static class RepartoActividades
{
    /// <returns>Los importes en el mismo orden que <paramref name="partes"/>; siempre suman <paramref name="total"/>.</returns>
    public static IReadOnlyList<decimal> Repartir(IReadOnlyList<decimal> partes, decimal total)
    {
        if (partes.Count == 0) return [];
        var suma = partes.Sum();
        var resultado = new decimal[partes.Count];
        var acumulado = 0m;
        for (var i = 0; i < partes.Count - 1; i++)
        {
            // Si ninguna tiene precio (plan sin cargo), partes iguales.
            var proporcion = suma > 0 ? partes[i] / suma : 1m / partes.Count;
            resultado[i] = Math.Round(total * proporcion, 2, MidpointRounding.AwayFromZero);
            acumulado += resultado[i];
        }
        resultado[^1] = total - acumulado;
        return resultado;
    }
}
