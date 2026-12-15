namespace GymApp.Api.Models;

public enum TipoNotificacion
{
    CuotaPorVencer,
    RecordatorioPago,
    SinVenir,
    AptoPorVencer,
    Cumpleanios,
    SubirCarga,
    AptoParaRevisar,
    AptoAprobado,
    AptoRechazado,
    /// <summary>Resumen diario para la administración (agrupa varios socios).</summary>
    Resumen,
    MedallaGanada,
    DesafioCumplido,
    CanjePedido,
    CanjeEntregado,
    CanjeCancelado,
    FallaReportada
}

/// <summary>Aviso interno para un usuario (socio, profesor o administrador). Se ve en la campanita.</summary>
public class Notificacion
{
    public long Id { get; set; }

    public Guid UsuarioId { get; set; }
    public ApplicationUser Usuario { get; set; } = null!;

    public TipoNotificacion Tipo { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string Mensaje { get; set; } = string.Empty;

    /// <summary>Ruta del front a la que lleva el aviso (por ejemplo /admin/cuotas?f=PorVencer).</summary>
    public string? Link { get; set; }

    /// <summary>Socio al que se refiere, si corresponde.</summary>
    public int? SocioId { get; set; }

    /// <summary>Momento de creación, en UTC.</summary>
    public DateTime Fecha { get; set; }

    /// <summary>Momento en que la leyó, en UTC. Null = sin leer.</summary>
    public DateTime? FechaLeida { get; set; }

    /// <summary>
    /// Identifica el aviso para no repetirlo (única por usuario): por ejemplo "CuotaPorVencer:15:7".
    /// Si el proceso diario corre dos veces, el mismo aviso no se genera de nuevo.
    /// </summary>
    public string Clave { get; set; } = string.Empty;
}

/// <summary>Cada corrida del proceso diario de alertas.</summary>
public class EjecucionAlertas
{
    public int Id { get; set; }

    /// <summary>Día del gimnasio para el que se generaron las alertas.</summary>
    public DateOnly Dia { get; set; }

    public DateTime Inicio { get; set; }
    public DateTime? Fin { get; set; }

    /// <summary>True si la pidió un administrador desde la pantalla (no cuenta como la corrida del día).</summary>
    public bool Manual { get; set; }

    public int Generadas { get; set; }
    public string? Error { get; set; }
}
