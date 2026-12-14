using System.ComponentModel.DataAnnotations;
using GymApp.Api.Models;

namespace GymApp.Api.DTOs;

public record HorarioDto(
    [Required(ErrorMessage = "Indicá el día.")] DiaSemana? Dia,
    [Required(ErrorMessage = "Indicá la hora de inicio.")] TimeOnly? Desde,
    [Required(ErrorMessage = "Indicá la hora de fin.")] TimeOnly? Hasta,
    [MaxLength(100)] string? Actividad);

public record ProfesorDto(
    int Id,
    string Nombre,
    string Apellido,
    string Dni,
    string Email,
    bool EmailConfirmado,
    string? Telefono,
    string? Especialidad,
    bool Activo,
    DateTime FechaAlta,
    int AlumnosActivos,
    IReadOnlyList<HorarioDto> Horarios);

public record CrearProfesorRequest(
    [Required(ErrorMessage = "El nombre es obligatorio."), MaxLength(100)] string Nombre,
    [Required(ErrorMessage = "El apellido es obligatorio."), MaxLength(100)] string Apellido,
    [Required(ErrorMessage = "El DNI es obligatorio."), RegularExpression(@"^\d{6,10}$", ErrorMessage = "El DNI debe tener solo números (6 a 10 dígitos).")] string Dni,
    [Required(ErrorMessage = "El email es obligatorio."), EmailAddress(ErrorMessage = "El email no es válido."), MaxLength(256)] string Email,
    [MaxLength(30)] string? Telefono,
    [MaxLength(150)] string? Especialidad,
    [Required(ErrorMessage = "La contraseña inicial es obligatoria.")] string Password);

public record EditarProfesorRequest(
    [Required(ErrorMessage = "El nombre es obligatorio."), MaxLength(100)] string Nombre,
    [Required(ErrorMessage = "El apellido es obligatorio."), MaxLength(100)] string Apellido,
    [Required(ErrorMessage = "El DNI es obligatorio."), RegularExpression(@"^\d{6,10}$", ErrorMessage = "El DNI debe tener solo números (6 a 10 dígitos).")] string Dni,
    [Required(ErrorMessage = "El email es obligatorio."), EmailAddress(ErrorMessage = "El email no es válido."), MaxLength(256)] string Email,
    [MaxLength(30)] string? Telefono,
    [MaxLength(150)] string? Especialidad);


public record GuardarHorariosRequest([Required] IReadOnlyList<HorarioDto> Horarios);

/// <summary>Una franja de la grilla semanal de horarios de todos los profesores.</summary>
public record FranjaHorarioDto(int ProfesorId, string Profesor, DiaSemana Dia, TimeOnly Desde, TimeOnly Hasta, string? Actividad);

/// <summary>Lo que ve el profesor al entrar.</summary>
public record ResumenProfesorDto(
    string Nombre,
    int Alumnos,
    IReadOnlyList<AlumnoBreveDto> AdentroAhora,
    IReadOnlyList<SesionAlumnoDto> SesionesHoy,
    IReadOnlyList<SugerenciaAlumnoDto> ParaSubirCarga,
    IReadOnlyList<AlumnoBreveDto> SinVenir,
    IReadOnlyList<RutinaListadoDto> Borradores,
    IReadOnlyList<FranjaHorarioDto> MisHorarios,
    int DiasSinVenir);

public record AlumnoBreveDto(int SocioId, string Nombre, string? Detalle);

public record SesionAlumnoDto(long SesionId, int SocioId, string Socio, string Dia, DateTime FechaRegistro);

public record SugerenciaAlumnoDto(int SocioId, string Socio, string Ejercicio, string Mensaje);
