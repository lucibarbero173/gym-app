using Microsoft.Extensions.Options;

namespace GymApp.Api.Services.Common;

/// <summary>Fecha y hora actuales. Los momentos se manejan en UTC; "hoy" es el día calendario en la zona del gimnasio.</summary>
public interface IReloj
{
    DateTime AhoraUtc { get; }
    DateOnly Hoy { get; }

    /// <summary>Convierte un día calendario del gimnasio al instante UTC en que empieza.</summary>
    DateTime InicioDelDiaUtc(DateOnly fecha);

    /// <summary>Convierte un instante UTC a la hora local del gimnasio.</summary>
    DateTime ALocal(DateTime utc);
}

public class Reloj(IOptions<GimnasioOptions> opciones) : IReloj
{
    private readonly TimeZoneInfo _zona = TimeZoneInfo.FindSystemTimeZoneById(opciones.Value.ZonaHoraria);

    public DateTime AhoraUtc => DateTime.UtcNow;

    public DateOnly Hoy => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, _zona));

    public DateTime ALocal(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), _zona);

    public DateTime InicioDelDiaUtc(DateOnly fecha) =>
        TimeZoneInfo.ConvertTimeToUtc(fecha.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified), _zona);
}
