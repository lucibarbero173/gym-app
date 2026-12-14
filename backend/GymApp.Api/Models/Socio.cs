namespace GymApp.Api.Models;

public enum EstadoSocio
{
    Activo,
    Inactivo,
    Suspendido
}

public class Socio
{
    public int Id { get; set; }

    public Guid UsuarioId { get; set; }
    public ApplicationUser Usuario { get; set; } = null!;

    public string Nombre { get; set; } = string.Empty;
    public string Apellido { get; set; } = string.Empty;
    public string Dni { get; set; } = string.Empty;
    public string? Telefono { get; set; }
    public DateOnly? FechaNacimiento { get; set; }
    public EstadoSocio Estado { get; set; } = EstadoSocio.Activo;

    /// <summary>Momento del alta, en UTC.</summary>
    public DateTime FechaInscripcion { get; set; }

    public ContactoEmergencia ContactoEmergencia { get; set; } = new();

    /// <summary>
    /// Vencimiento del último certificado de aptitud física aprobado. Null = no cargado.
    /// Lo actualiza la aprobación de un <see cref="CertificadoAptitud"/>.
    /// </summary>
    public DateOnly? AptoFisicoVencimiento { get; set; }

    /// <summary>Si es true, los profesores que le armaron una rutina pueden ver sus fotos de progreso.</summary>
    public bool CompartirFotosConProfesores { get; set; }

    /// <summary>Cuándo pasó a Inactivo (UTC). Null si no está inactivo. Se usa para contar las bajas del mes.</summary>
    public DateTime? FechaBaja { get; set; }

    /// <summary>Desde qué día está en riesgo alto de abandono (lo mantiene el proceso diario de alertas). Null si no lo está.</summary>
    public DateOnly? RiesgoAltoDesde { get; set; }

    /// <summary>Si es true, no aparece en el ranking mensual (por defecto aparece).</summary>
    public bool OcultarEnRanking { get; set; }

    public List<Membresia> Membresias { get; set; } = [];
}

/// <summary>Tipo complejo: se guarda en columnas de la tabla Socios.</summary>
public class ContactoEmergencia
{
    public string? Nombre { get; set; }
    public string? Telefono { get; set; }
    public string? Vinculo { get; set; }
}
