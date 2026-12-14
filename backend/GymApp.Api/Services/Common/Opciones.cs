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
}
