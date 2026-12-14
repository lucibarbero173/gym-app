namespace GymApp.Api.Services.Common;

public class JwtOptions
{
    public const string Seccion = "Jwt";
    public string Key { get; set; } = string.Empty;
    public string Issuer { get; set; } = "GymApp";
    public string Audience { get; set; } = "GymApp";
    public int ExpiracionHoras { get; set; } = 8;
}

public class EmailOptions
{
    public const string Seccion = "Email";
    public string Host { get; set; } = "smtp.gmail.com";
    public int Port { get; set; } = 587;
    /// <summary>Cuenta de Gmail que envía. Si está vacía, los emails se escriben en el log.</summary>
    public string? Usuario { get; set; }
    /// <summary>Contraseña de aplicación de Google (user-secrets).</summary>
    public string? Password { get; set; }
    public string NombreRemitente { get; set; } = "Gym App";
}

public class FrontendOptions
{
    public const string Seccion = "Frontend";
    /// <summary>URL base del front, para armar los links de los emails y CORS.</summary>
    public string Url { get; set; } = "http://localhost:5173";
}

public class GimnasioOptions
{
    public const string Seccion = "Gimnasio";
    /// <summary>Zona horaria del gimnasio (IANA), para saber qué día es "hoy".</summary>
    public string ZonaHoraria { get; set; } = "America/Argentina/Buenos_Aires";
    /// <summary>Días antes del vencimiento en que una cuota se considera "por vencer".</summary>
    public int DiasAvisoVencimiento { get; set; } = 7;

    /// <summary>
    /// Día del mes hasta el cual (inclusive) se puede pagar la cuota sin que se bloquee el acceso.
    /// Aplica al mes en que empieza la cuota; si empieza después de ese día, se paga el día de inicio.
    /// </summary>
    public int DiaLimitePago { get; set; } = 10;

    /// <summary>Horas después de la entrada en que la visita se cierra sola si el socio no registró la salida.</summary>
    public int HorasMaximasEstadia { get; set; } = 3;

    /// <summary>Segundos de validez del QR dinámico.</summary>
    public int QrValidezSegundos { get; set; } = 30;

    /// <summary>Capacidad del gimnasio (personas), para mostrar qué tan lleno está.</summary>
    public int Capacidad { get; set; } = 80;

    /// <summary>
    /// Sesiones seguidas en las que el socio tiene que completar todas las series y repeticiones
    /// con el mismo peso para sugerirle subir la carga.
    /// </summary>
    public int SesionesParaSubirCarga { get; set; } = 2;
}
