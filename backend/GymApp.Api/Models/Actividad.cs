namespace GymApp.Api.Models;

/// <summary>
/// Actividad del gimnasio (Musculación, Boxeo, Spinning...). Solo en la versión con actividades
/// (Gimnasio:ConActividades). No se borra: se desactiva.
/// </summary>
public class Actividad
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Si los que la hacen siguen una rutina personal. Si no, el socio no ve esa sección.</summary>
    public bool UsaRutinas { get; set; }

    public bool Activa { get; set; } = true;
}

/// <summary>Qué parte del precio de un plan corresponde a cada actividad. Las partes suman el precio.</summary>
public class PlanActividad
{
    public int PlanId { get; set; }
    public int ActividadId { get; set; }
    public Actividad Actividad { get; set; } = null!;
    public decimal Importe { get; set; }
}

/// <summary>
/// Copia del reparto del plan al asignar la cuota, ajustada al precio acordado:
/// si después cambia el plan, los números de los meses anteriores no se mueven.
/// </summary>
public class MembresiaActividad
{
    public int MembresiaId { get; set; }
    public int ActividadId { get; set; }
    public Actividad Actividad { get; set; } = null!;
    public decimal Importe { get; set; }
}
