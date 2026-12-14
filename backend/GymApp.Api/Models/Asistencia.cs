namespace GymApp.Api.Models;

public enum MetodoAcceso
{
    QR,
    DNI,
    Manual
}

/// <summary>Una visita al gimnasio: entrada y (cuando corresponda) salida.</summary>
public class Asistencia
{
    public long Id { get; set; }

    public int SocioId { get; set; }
    public Socio Socio { get; set; } = null!;

    /// <summary>Membresía que habilitó el ingreso. Null en ingresos manuales sin membresía vigente.</summary>
    public int? MembresiaId { get; set; }
    public Membresia? Membresia { get; set; }

    /// <summary>Momento de entrada, en UTC.</summary>
    public DateTime FechaEntrada { get; set; }

    /// <summary>Momento de salida, en UTC. Null mientras el socio está adentro.</summary>
    public DateTime? FechaSalida { get; set; }

    /// <summary>True si la salida la cerró el sistema por superar el máximo de horas.</summary>
    public bool SalidaAutomatica { get; set; }

    public MetodoAcceso Metodo { get; set; }

    /// <summary>Lector o kiosco que registró la entrada (si fue un dispositivo).</summary>
    public int? DispositivoId { get; set; }
    public Dispositivo? Dispositivo { get; set; }

    /// <summary>Usuario que registró la entrada (si fue una persona, por ejemplo un ingreso manual).</summary>
    public Guid? RegistradoPorId { get; set; }
    public ApplicationUser? RegistradoPor { get; set; }
}
