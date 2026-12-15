namespace GymApp.Api.Models;

/// <summary>Categoría de gasto (Alquiler, Sueldos, Servicios...). La administra el admin; no se borra, se desactiva.</summary>
public class CategoriaGasto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public bool Activa { get; set; } = true;

    /// <summary>Categorías sembradas que usa Equipamiento (el admin puede renombrarlas: el id no cambia).</summary>
    public const int IdMantenimiento = 4;
    public const int IdEquipamiento = 5;
}

public enum EstadoGasto
{
    Registrado,
    Anulado
}

/// <summary>Un gasto del gimnasio, para calcular la rentabilidad.</summary>
public class Gasto
{
    public int Id { get; set; }

    /// <summary>Día del gasto (calendario, sin hora).</summary>
    public DateOnly Fecha { get; set; }

    public int CategoriaId { get; set; }
    public CategoriaGasto Categoria { get; set; } = null!;

    public string Descripcion { get; set; } = string.Empty;
    public decimal Importe { get; set; }
    public MedioPago MedioPago { get; set; }
    public string? Proveedor { get; set; }

    /// <summary>Gasto fijo mensual (alquiler, sueldos...): a principio de mes se propone cargarlo de nuevo.</summary>
    public bool EsFijo { get; set; }

    /// <summary>Clave del comprobante en el almacenamiento privado (PDF o foto), si se subió.</summary>
    public string? Comprobante { get; set; }
    public string? ComprobanteContentType { get; set; }

    public EstadoGasto Estado { get; set; } = EstadoGasto.Registrado;
    public string? MotivoAnulacion { get; set; }

    public Guid? RegistradoPorId { get; set; }
    public ApplicationUser? RegistradoPor { get; set; }
    public DateTime FechaRegistro { get; set; }
}
