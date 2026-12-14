namespace GymApp.Api.Models;

/// <summary>Ingreso rechazado, con los motivos. Sirve para que el gimnasio vea quién rebotó y por qué.</summary>
public class IntentoAcceso
{
    public long Id { get; set; }

    /// <summary>Momento del intento, en UTC.</summary>
    public DateTime Fecha { get; set; }

    public MetodoAcceso Metodo { get; set; }

    /// <summary>Socio identificado (null si el QR era inválido o el DNI no existe).</summary>
    public int? SocioId { get; set; }
    public Socio? Socio { get; set; }

    public string? DniIngresado { get; set; }

    public int? DispositivoId { get; set; }
    public Dispositivo? Dispositivo { get; set; }

    /// <summary>Motivos del rechazo, separados por " | ".</summary>
    public string Motivos { get; set; } = string.Empty;
}
