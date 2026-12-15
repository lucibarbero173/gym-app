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
    /// Versión con actividades: los planes son de una actividad o combinados, y las rutinas se muestran
    /// solo a quien hace una actividad que las usa. Apagado, es la versión de un gimnasio solo.
    /// </summary>
    public bool ConActividades { get; set; }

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

    /// <summary>MET de una sesión de musculación, para estimar calorías (MET × kg × horas).</summary>
    public decimal MetEntrenamiento { get; set; } = 5.0m;

    /// <summary>Peso que se usa para estimar calorías si el socio no cargó el suyo.</summary>
    public decimal PesoReferenciaKg { get; set; } = 70m;

    /// <summary>Minutos que se cuentan por visita cuando la salida la cerró el sistema (no se sabe cuánto se quedó).</summary>
    public int MinutosVisitaSinSalida { get; set; } = 60;
}

public class AlmacenamientoOptions
{
    public const string Seccion = "Almacenamiento";

    /// <summary>
    /// Carpeta de los archivos privados (fotos de progreso, comprobantes). Tiene que estar fuera de wwwroot.
    /// Si es relativa, se toma desde la carpeta del proyecto (ContentRoot).
    /// </summary>
    public string Ruta { get; set; } = "App_Data/privado";

    /// <summary>Tamaño máximo de un archivo subido, en MB.</summary>
    public int MaximoMb { get; set; } = 10;
}

public class AlertasOptions
{
    public const string Seccion = "Alertas";

    /// <summary>Hora (en la zona del gimnasio) a la que corre el proceso diario.</summary>
    public TimeOnly Hora { get; set; } = new(8, 0);

    /// <summary>Días antes del vencimiento de la cuota en que se avisa al socio (además del día anterior).</summary>
    public int DiasAvisoCuota { get; set; } = 7;

    /// <summary>Días antes del límite de pago en que se le recuerda al socio que tiene saldo (además del mismo día).</summary>
    public int DiasAvisoPago { get; set; } = 3;

    /// <summary>Días sin venir a partir de los cuales se avisa (al socio, a su profe y a la administración).</summary>
    public int DiasSinVenir { get; set; } = 15;

    /// <summary>Días antes de un mantenimiento preventivo en que se avisa a la administración.</summary>
    public int DiasAvisoMantenimiento { get; set; } = 7;

    /// <summary>Las notificaciones leídas se borran después de estos días; las no leídas, al doble.</summary>
    public int DiasRetencion { get; set; } = 90;
}

/// <summary>Indicadores del negocio (Gym Intelligence) y reglas del riesgo de abandono.</summary>
public class NegocioOptions
{
    public const string Seccion = "Negocio";

    /// <summary>Días después del vencimiento sin renovar a partir de los cuales el socio cuenta como baja.</summary>
    public int DiasParaBaja { get; set; } = 30;

    /// <summary>Visitas por semana (promedio de las últimas 4) para considerar que viene con regularidad.</summary>
    public int VisitasSemanalesRegular { get; set; } = 2;

    /// <summary>Puntaje desde el que el riesgo es alto (genera alerta) y desde el que es medio.</summary>
    public int UmbralRiesgoAlto { get; set; } = 50;
    public int UmbralRiesgoMedio { get; set; } = 30;

    /// <summary>Días sin venir que suman puntos, y cuántos.</summary>
    public int DiasSinVenirRiesgo { get; set; } = 15;
    public int PuntosSinVenir { get; set; } = 25;
    public int DiasSinVenirRiesgoGrave { get; set; } = 30;
    public int PuntosSinVenirGrave { get; set; } = 35;

    /// <summary>La frecuencia de las últimas 4 semanas cayó más de este porcentaje respecto de las 8 anteriores.</summary>
    public int PorcentajeCaidaFrecuencia { get; set; } = 50;
    public int PuntosCaidaFrecuencia { get; set; } = 30;

    public int PuntosCuotaVencida { get; set; } = 25;
    public int PuntosDeuda { get; set; } = 10;

    /// <summary>Socio nuevo (menos de estos días) que viene menos de una vez por semana.</summary>
    public int DiasSocioNuevo { get; set; } = 60;
    public int PuntosNuevoPocaAsistencia { get; set; } = 10;
}

/// <summary>Puntos, rachas y ranking (Fase 7).</summary>
public class GamificacionOptions
{
    public const string Seccion = "Gamificacion";

    /// <summary>Por cada día que vino al gimnasio.</summary>
    public int PuntosAsistencia { get; set; } = 10;

    /// <summary>Por registrar el entrenamiento de su rutina un día que vino (uno por día).</summary>
    public int PuntosEntrenamiento { get; set; } = 5;

    /// <summary>Días por semana para sumar a la racha si el socio no fijó su propia meta.</summary>
    public int DiasSemanaRacha { get; set; } = 2;

    /// <summary>Cuántos se muestran en el ranking mensual.</summary>
    public int TamanioRanking { get; set; } = 10;
}
