namespace GymApp.Api.Models;

public enum MedioPago
{
    Efectivo,
    Transferencia,
    Tarjeta,
    MercadoPago
}

public enum EstadoPago
{
    Pendiente,
    Pagado,
    Anulado
}

public class Pago
{
    public int Id { get; set; }

    public int MembresiaId { get; set; }
    public Membresia Membresia { get; set; } = null!;

    public decimal Importe { get; set; }

    /// <summary>Momento del pago, en UTC.</summary>
    public DateTime Fecha { get; set; }

    public MedioPago MedioPago { get; set; }
    public EstadoPago Estado { get; set; }
    public string? Observaciones { get; set; }
    public string? MotivoAnulacion { get; set; }

    public Guid? RegistradoPorId { get; set; }
    public ApplicationUser? RegistradoPor { get; set; }
}
