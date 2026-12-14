namespace GymApp.Api.Models;

/// <summary>Auditoría: qué cambió, quién lo hizo y cuándo.</summary>
public class Historial
{
    public long Id { get; set; }

    /// <summary>Momento del cambio, en UTC.</summary>
    public DateTime Fecha { get; set; }

    /// <summary>Quién hizo el cambio. Null si lo hizo el sistema.</summary>
    public Guid? UsuarioId { get; set; }
    public ApplicationUser? Usuario { get; set; }

    /// <summary>Socio afectado, si corresponde. Permite ver el historial completo de un socio.</summary>
    public int? SocioId { get; set; }
    public Socio? Socio { get; set; }

    /// <summary>Nombre de la entidad: Socio, Membresia, Pago...</summary>
    public string Entidad { get; set; } = string.Empty;
    public string EntidadId { get; set; } = string.Empty;

    /// <summary>Acción corta: Alta, Edicion, CambioEstado, Anulacion...</summary>
    public string Accion { get; set; } = string.Empty;

    /// <summary>Descripción legible del cambio.</summary>
    public string Detalle { get; set; } = string.Empty;
}
