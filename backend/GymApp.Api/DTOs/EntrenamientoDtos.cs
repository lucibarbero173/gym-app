using System.ComponentModel.DataAnnotations;
using GymApp.Api.Models;

namespace GymApp.Api.DTOs;

// ---------- Biblioteca de ejercicios ----------

public record EjercicioDto(int Id, string Nombre, GrupoMuscular GrupoMuscular, string? Descripcion, string? VideoUrl, bool Activo);

public record GuardarEjercicioRequest(
    [Required(ErrorMessage = "El nombre es obligatorio."), MaxLength(120)] string Nombre,
    [Required(ErrorMessage = "Elegí el grupo muscular.")] GrupoMuscular? GrupoMuscular,
    [MaxLength(1000)] string? Descripcion,
    [MaxLength(500), Url(ErrorMessage = "El link del video no es válido.")] string? VideoUrl);

// ---------- Rutinas ----------

public record RutinaEjercicioDto(
    int Id,
    int EjercicioId,
    string Ejercicio,
    GrupoMuscular GrupoMuscular,
    string? VideoUrl,
    int Orden,
    int Series,
    int? RepeticionesMin,
    int? RepeticionesMax,
    int? Segundos,
    decimal? PesoSugerido,
    int? DescansoSegundos,
    string? Nota);

public record RutinaDiaDto(int Id, int Orden, string Nombre, IReadOnlyList<DiaSemana> DiasSemana, IReadOnlyList<RutinaEjercicioDto> Ejercicios);

public record RutinaListadoDto(
    int Id,
    string Nombre,
    int SocioId,
    string Socio,
    int ProfesorId,
    string Profesor,
    ObjetivoRutina Objetivo,
    EstadoRutina Estado,
    DateOnly FechaInicio,
    DateOnly? FechaFin,
    int CantidadDias,
    DateTime FechaModificacion);

public record RutinaDto(
    int Id,
    string Nombre,
    int SocioId,
    string Socio,
    int ProfesorId,
    string Profesor,
    ObjetivoRutina Objetivo,
    EstadoRutina Estado,
    DateOnly FechaInicio,
    DateOnly? FechaFin,
    string? Observaciones,
    DateTime FechaModificacion,
    bool PuedeEditar,
    IReadOnlyList<RutinaDiaDto> Dias);

/// <summary>Un ejercicio de la rutina al guardarla. Id null = nuevo; si viene, se actualiza el existente (y conserva su historial).</summary>
public record GuardarRutinaEjercicio(
    int? Id,
    [Required(ErrorMessage = "Elegí el ejercicio.")] int? EjercicioId,
    [Range(1, 20, ErrorMessage = "Las series tienen que ser entre 1 y 20.")] int Series,
    [Range(1, 200, ErrorMessage = "Las repeticiones tienen que ser entre 1 y 200.")] int? RepeticionesMin,
    [Range(1, 200, ErrorMessage = "Las repeticiones tienen que ser entre 1 y 200.")] int? RepeticionesMax,
    [Range(1, 7200, ErrorMessage = "La duración tiene que ser entre 1 segundo y 2 horas.")] int? Segundos,
    [Range(0, 1000, ErrorMessage = "El peso sugerido no es válido.")] decimal? PesoSugerido,
    [Range(0, 900, ErrorMessage = "El descanso tiene que ser de hasta 15 minutos.")] int? DescansoSegundos,
    [MaxLength(300)] string? Nota);

public record GuardarRutinaDia(
    int? Id,
    [Required(ErrorMessage = "Poné un nombre al día (por ejemplo, Día A – Pecho)."), MaxLength(100)] string Nombre,
    IReadOnlyList<DiaSemana>? DiasSemana,
    [Required] IReadOnlyList<GuardarRutinaEjercicio> Ejercicios);

public record GuardarRutinaRequest(
    [Required(ErrorMessage = "Elegí el socio.")] int? SocioId,
    [Required(ErrorMessage = "Poné un nombre a la rutina."), MaxLength(120)] string Nombre,
    [Required(ErrorMessage = "Elegí el objetivo.")] ObjetivoRutina? Objetivo,
    [Required(ErrorMessage = "Indicá la fecha de inicio.")] DateOnly? FechaInicio,
    DateOnly? FechaFin,
    [MaxLength(2000)] string? Observaciones,
    [Required] IReadOnlyList<GuardarRutinaDia> Dias,
    /// <summary>Solo para el administrador: a qué profesor le pertenece. El profesor siempre crea a su nombre.</summary>
    int? ProfesorId);

public record DuplicarRutinaRequest([Required(ErrorMessage = "Elegí el socio.")] int? SocioId);

public record ReasignarRutinaRequest([Required(ErrorMessage = "Elegí el profesor.")] int? ProfesorId);

// ---------- Alumnos (vista del profesor, sin datos sensibles) ----------

public record AlumnoListadoDto(
    int Id,
    string Nombre,
    string Apellido,
    EstadoSocio Estado,
    bool EsMiAlumno,
    string? RutinaActiva,
    string? ProfesorRutina,
    DateTime? UltimaVisita,
    DateOnly? UltimaSesion);

public record AlumnoDto(
    int Id,
    string Nombre,
    string Apellido,
    int? Edad,
    string Email,
    string? Telefono,
    ContactoEmergenciaDto ContactoEmergencia,
    EstadoSocio Estado,
    bool EsMiAlumno,
    bool AdentroAhora,
    int VisitasEsteMes,
    DateTime? UltimaVisita,
    IReadOnlyList<RutinaListadoDto> Rutinas,
    IReadOnlyList<SesionDto> UltimasSesiones,
    IReadOnlyList<SugerenciaCargaDto> Sugerencias,
    /// <summary>True si es mi alumno y compartió sus fotos de progreso conmigo.</summary>
    bool FotosCompartidas);

// ---------- Sesiones de entrenamiento (socio) ----------

public record SerieRealizadaDto(int NumeroSerie, int? Repeticiones, int? Segundos, decimal? Peso);

public record RegistroEjercicioRequest(
    [Required] int? RutinaEjercicioId,
    [Required] IReadOnlyList<RegistrarSerieRequest> Series);

public record RegistrarSerieRequest(
    [Range(0, 500, ErrorMessage = "Las repeticiones no son válidas.")] int? Repeticiones,
    [Range(0, 7200, ErrorMessage = "La duración no es válida.")] int? Segundos,
    [Range(0, 1000, ErrorMessage = "El peso no es válido.")] decimal? Peso);

public record RegistrarSesionRequest(
    [Required(ErrorMessage = "Indicá qué día de la rutina hiciste.")] int? RutinaDiaId,
    [Required] IReadOnlyList<RegistroEjercicioRequest> Ejercicios,
    [MaxLength(500)] string? Comentario);

public record EjercicioRealizadoDto(int EjercicioId, string Ejercicio, IReadOnlyList<SerieRealizadaDto> Series);

public record SesionDto(long Id, DateOnly Fecha, DateTime FechaRegistro, string Dia, string? Comentario, IReadOnlyList<EjercicioRealizadoDto> Ejercicios);

public record SugerenciaCargaDto(int RutinaEjercicioId, int EjercicioId, string Ejercicio, string Mensaje, decimal PesoActual);

public record ResultadoSesionDto(SesionDto Sesion, IReadOnlyList<SugerenciaCargaDto> Sugerencias);

/// <summary>Un ejercicio de mi rutina, con lo que hice la última vez para precargar los valores.</summary>
public record MiEjercicioDto(RutinaEjercicioDto Prescripcion, IReadOnlyList<SerieRealizadaDto> UltimaVez, DateOnly? FechaUltimaVez, SugerenciaCargaDto? Sugerencia);

public record MiDiaDto(int Id, int Orden, string Nombre, IReadOnlyList<DiaSemana> DiasSemana, bool HechoHoy, IReadOnlyList<MiEjercicioDto> Ejercicios);

public record MiRutinaDto(
    int Id,
    string Nombre,
    ObjetivoRutina Objetivo,
    string Profesor,
    DateOnly FechaInicio,
    DateOnly? FechaFin,
    string? Observaciones,
    /// <summary>El día que le toca hoy: el asignado a este día de la semana o, si no hay, el siguiente al último que hizo.</summary>
    int? DiaSugeridoId,
    int SesionesEsteMes,
    IReadOnlyList<MiDiaDto> Dias);

// ---------- Progreso ----------

public record PuntoProgresoDto(DateOnly Fecha, decimal? PesoMaximo, int RepeticionesTotales, decimal Volumen, int Series);

public record ProgresoEjercicioDto(int EjercicioId, string Ejercicio, IReadOnlyList<PuntoProgresoDto> Puntos);
