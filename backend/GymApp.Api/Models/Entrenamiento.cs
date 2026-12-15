namespace GymApp.Api.Models;

public enum GrupoMuscular
{
    Pecho,
    Espalda,
    Hombros,
    Biceps,
    Triceps,
    Piernas,
    Gluteos,
    Abdomen,
    Cardio,
    CuerpoCompleto
}

/// <summary>Ejercicio de la biblioteca del gimnasio. Se reutiliza en todas las rutinas.</summary>
public class Ejercicio
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public GrupoMuscular GrupoMuscular { get; set; }
    public string? Descripcion { get; set; }

    /// <summary>Link a un video demostrativo (YouTube, Vimeo...). No se suben archivos.</summary>
    public string? VideoUrl { get; set; }

    public bool Activo { get; set; } = true;
}

public enum EstadoRutina
{
    /// <summary>En preparación: el socio no la ve. Los borradores de la IA (Fase 8) también empiezan así.</summary>
    Borrador,
    /// <summary>La que el socio está haciendo. Hay una sola activa por socio.</summary>
    Activa,
    Finalizada
}

public enum ObjetivoRutina
{
    Hipertrofia,
    Fuerza,
    BajarDePeso,
    Resistencia,
    General
}

public class Rutina
{
    public int Id { get; set; }

    public int SocioId { get; set; }
    public Socio Socio { get; set; } = null!;

    public int ProfesorId { get; set; }
    public Profesor Profesor { get; set; } = null!;

    public string Nombre { get; set; } = string.Empty;
    public ObjetivoRutina Objetivo { get; set; }
    public DateOnly FechaInicio { get; set; }
    public DateOnly? FechaFin { get; set; }
    public EstadoRutina Estado { get; set; } = EstadoRutina.Borrador;
    public string? Observaciones { get; set; }

    public DateTime FechaCreacion { get; set; }
    public DateTime FechaModificacion { get; set; }

    public List<RutinaDia> Dias { get; set; } = [];
}

/// <summary>Un día de la rutina ("Día A – Pecho y tríceps") y en qué días de la semana se hace.</summary>
public class RutinaDia
{
    public int Id { get; set; }
    public int RutinaId { get; set; }
    public Rutina Rutina { get; set; } = null!;

    public int Orden { get; set; }
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Días de la semana como máscara de bits (ver <see cref="DiasSemana"/>). 0 = sin día fijo.</summary>
    public int DiasSemana { get; set; }

    public List<RutinaEjercicio> Ejercicios { get; set; } = [];
}

/// <summary>Un ejercicio dentro de un día de la rutina, con la prescripción del profesor.</summary>
public class RutinaEjercicio
{
    public int Id { get; set; }
    public int RutinaDiaId { get; set; }
    public RutinaDia RutinaDia { get; set; } = null!;

    public int EjercicioId { get; set; }
    public Ejercicio Ejercicio { get; set; } = null!;

    public int Orden { get; set; }
    public int Series { get; set; }

    /// <summary>Repeticiones: un número (Min) o un rango (Min a Max). Null si el ejercicio es por tiempo.</summary>
    public int? RepeticionesMin { get; set; }
    public int? RepeticionesMax { get; set; }

    /// <summary>Duración de cada serie, para ejercicios por tiempo (plancha, cardio).</summary>
    public int? Segundos { get; set; }

    public decimal? PesoSugerido { get; set; }

    /// <summary>Cuándo cambió el profesor el peso con la rutina ya activa (UTC). Null si sigue siendo el original.</summary>
    public DateTime? FechaPesoSugerido { get; set; }

    public int? DescansoSegundos { get; set; }
    public string? Nota { get; set; }
}

/// <summary>Un entrenamiento que registró el socio: qué día de la rutina hizo y cuándo.</summary>
public class SesionEntrenamiento
{
    public long Id { get; set; }

    public int SocioId { get; set; }
    public Socio Socio { get; set; } = null!;

    public int RutinaId { get; set; }
    public Rutina Rutina { get; set; } = null!;

    /// <summary>Si el profesor borra el día de la rutina, la sesión queda (con el nombre guardado abajo).</summary>
    public int? RutinaDiaId { get; set; }
    public RutinaDia? RutinaDia { get; set; }
    public string NombreDia { get; set; } = string.Empty;

    /// <summary>Día calendario del entrenamiento, en la zona del gimnasio.</summary>
    public DateOnly Fecha { get; set; }
    /// <summary>Momento en que se registró, en UTC.</summary>
    public DateTime FechaRegistro { get; set; }

    public string? Comentario { get; set; }

    public List<RegistroSerie> Series { get; set; } = [];
}

/// <summary>Lo que hizo el socio en una serie. Apunta al ejercicio de la biblioteca para armar el historial entre rutinas.</summary>
public class RegistroSerie
{
    public long Id { get; set; }
    public long SesionId { get; set; }
    public SesionEntrenamiento Sesion { get; set; } = null!;

    public int EjercicioId { get; set; }
    public Ejercicio Ejercicio { get; set; } = null!;

    /// <summary>Prescripción a la que corresponde (null si el profesor después la sacó de la rutina).</summary>
    public int? RutinaEjercicioId { get; set; }
    public RutinaEjercicio? RutinaEjercicio { get; set; }

    public int NumeroSerie { get; set; }
    public int? Repeticiones { get; set; }
    public int? Segundos { get; set; }
    public decimal? Peso { get; set; }
}
