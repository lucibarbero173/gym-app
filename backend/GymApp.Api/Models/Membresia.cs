namespace GymApp.Api.Models;

/// <summary>
/// Estado guardado. "Vencida" no se guarda: se calcula comparando FechaVencimiento con la fecha de hoy.
/// </summary>
public enum EstadoMembresia
{
    Activa,
    Cancelada
}

public class Membresia
{
    public int Id { get; set; }

    public int SocioId { get; set; }
    public Socio Socio { get; set; } = null!;

    public int PlanId { get; set; }
    public Plan Plan { get; set; } = null!;

    /// <summary>Primer día de vigencia (fecha calendario del gimnasio).</summary>
    public DateOnly FechaInicio { get; set; }

    /// <summary>Último día de vigencia, inclusive.</summary>
    public DateOnly FechaVencimiento { get; set; }

    /// <summary>Precio acordado de la cuota. Se copia del plan al dar de alta y puede tener descuento.</summary>
    public decimal Precio { get; set; }

    public EstadoMembresia Estado { get; set; } = EstadoMembresia.Activa;

    /// <summary>Momento del alta, en UTC.</summary>
    public DateTime FechaCreacion { get; set; }

    public List<Pago> Pagos { get; set; } = [];

    public List<MembresiaActividad> Actividades { get; set; } = [];
}
