namespace GymApp.Api.Models;

public enum TipoMovimientoPuntos
{
    Asistencia,
    Entrenamiento,
    Medalla,
    Desafio,
    Canje,
    CanjeDevuelto
}

/// <summary>
/// Un movimiento de puntos del socio (positivo al ganar, negativo al canjear). El saldo es la suma.
/// La clave (única por socio) evita acreditar dos veces lo mismo: procesar de nuevo no duplica.
/// </summary>
public class MovimientoPuntos
{
    public long Id { get; set; }

    public int SocioId { get; set; }
    public Socio Socio { get; set; } = null!;

    /// <summary>Día al que corresponde (la visita, la medalla, el canje), en la zona del gimnasio. Define el mes del ranking.</summary>
    public DateOnly Fecha { get; set; }

    public int Puntos { get; set; }
    public TipoMovimientoPuntos Tipo { get; set; }
    public string Descripcion { get; set; } = string.Empty;
    public string Clave { get; set; } = string.Empty;
    public DateTime FechaRegistro { get; set; }
}

public enum TipoMedalla
{
    /// <summary>Días con asistencia en un mes calendario. Se puede ganar una vez por mes.</summary>
    AsistenciasMes,
    /// <summary>Semanas seguidas cumpliendo la meta de días.</summary>
    RachaSemanas,
    /// <summary>Días con asistencia desde que se inscribió.</summary>
    VisitasTotales,
    /// <summary>Metas de peso alcanzadas.</summary>
    MetasPeso,
    /// <summary>Meses desde la inscripción.</summary>
    Antiguedad
}

/// <summary>Medalla del catálogo. El admin ajusta nombre, umbral, puntos y si está activa; no se borran.</summary>
public class Medalla
{
    public int Id { get; set; }
    public TipoMedalla Tipo { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public int Umbral { get; set; }
    public int Puntos { get; set; }
    public bool Activa { get; set; } = true;
}

/// <summary>Medalla ganada. Periodo = "yyyy-MM" para las mensuales, vacío para las que se ganan una sola vez.</summary>
public class MedallaSocio
{
    public long Id { get; set; }

    public int SocioId { get; set; }
    public Socio Socio { get; set; } = null!;

    public int MedallaId { get; set; }
    public Medalla Medalla { get; set; } = null!;

    public string Periodo { get; set; } = string.Empty;
    public DateOnly Fecha { get; set; }
}

public enum TipoDesafio
{
    /// <summary>Días con asistencia dentro del desafío.</summary>
    Visitas,
    /// <summary>Entrenamientos de la rutina registrados en días que vino.</summary>
    Entrenamientos
}

/// <summary>Desafío individual: participan todos los socios activos y cada uno que llega a la meta gana los puntos.</summary>
public class Desafio
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public TipoDesafio Tipo { get; set; }
    public int Meta { get; set; }
    public DateOnly FechaInicio { get; set; }
    public DateOnly FechaFin { get; set; }
    public int PuntosPremio { get; set; }
    public bool Activo { get; set; } = true;
    public DateTime FechaCreacion { get; set; }

    public List<DesafioCumplido> Cumplidos { get; set; } = [];
}

public class DesafioCumplido
{
    public long Id { get; set; }

    public int DesafioId { get; set; }
    public Desafio Desafio { get; set; } = null!;

    public int SocioId { get; set; }
    public Socio Socio { get; set; } = null!;

    public DateOnly Fecha { get; set; }
}

/// <summary>Premio canjeable por puntos. Stock null = sin límite.</summary>
public class Premio
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public int CostoPuntos { get; set; }
    public int? Stock { get; set; }
    public bool Activo { get; set; } = true;
}

public enum EstadoCanje
{
    Pendiente,
    Entregado,
    Cancelado
}

/// <summary>
/// Pedido de canje del socio. Los puntos se descuentan al pedirlo; si se cancela, se devuelven.
/// </summary>
public class Canje
{
    public int Id { get; set; }

    public int SocioId { get; set; }
    public Socio Socio { get; set; } = null!;

    public int PremioId { get; set; }
    public Premio Premio { get; set; } = null!;

    /// <summary>Costo al momento de pedirlo (el premio puede cambiar de precio después).</summary>
    public int Puntos { get; set; }

    public EstadoCanje Estado { get; set; }
    public DateTime FechaSolicitud { get; set; }
    public DateTime? FechaResolucion { get; set; }
    public Guid? ResueltoPorId { get; set; }
    public string? MotivoCancelacion { get; set; }
}
