namespace GymApp.Api.Models;

public class Plan
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public decimal Precio { get; set; }
    public int DuracionDias { get; set; }

    /// <summary>Cantidad de accesos incluidos. Null = ilimitado.</summary>
    public int? CantidadAccesos { get; set; }

    public bool Activo { get; set; } = true;

    /// <summary>Una (plan individual) o varias (combinado). Vacío en la versión sin actividades.</summary>
    public List<PlanActividad> Actividades { get; set; } = [];
}
