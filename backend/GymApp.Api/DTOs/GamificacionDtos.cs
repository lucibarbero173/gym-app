using System.ComponentModel.DataAnnotations;
using GymApp.Api.Models;

namespace GymApp.Api.DTOs;

// ---------- Socio ----------

/// <summary>Racha en semanas (lunes a domingo) cumpliendo la meta de días.</summary>
public record RachaDto(int Actual, int Mejor, int MetaDias, int DiasEstaSemana, bool MetaPropia);

public record ProximaMedallaDto(int Id, string Nombre, string Descripcion, int Progreso, int Umbral);

public record ResumenGamificacionDto(
    int Saldo,
    int PuntosMes,
    RachaDto Racha,
    int? PuestoRanking,
    bool OcultoEnRanking,
    int MedallasGanadas,
    ProximaMedallaDto? ProximaMedalla,
    int CanjesPendientes);

public record MedallaProgresoDto(
    int Id,
    TipoMedalla Tipo,
    string Nombre,
    string Descripcion,
    int Umbral,
    int Puntos,
    int Progreso,
    /// <summary>Última vez que la ganó (null si nunca).</summary>
    DateOnly? Ganada,
    /// <summary>Cuántas veces la ganó (las mensuales se pueden repetir).</summary>
    int Veces);

public record FilaRankingDto(int Puesto, int SocioId, string Nombre, int Puntos, bool EsVos);

public record RankingDto(string Mes, IReadOnlyList<FilaRankingDto> Filas, FilaRankingDto? Yo, bool Oculto);

public record ParticiparRankingRequest(bool Ocultar);

public enum EstadoDesafio { Proximo, EnCurso, Terminado }

public record DesafioSocioDto(
    int Id,
    string Nombre,
    string? Descripcion,
    TipoDesafio Tipo,
    int Meta,
    int Progreso,
    DateOnly FechaInicio,
    DateOnly FechaFin,
    int PuntosPremio,
    EstadoDesafio Estado,
    DateOnly? Cumplido);

public record PremioDto(int Id, string Nombre, string? Descripcion, int CostoPuntos, int? Stock, bool Activo);

public record PremiosSocioDto(int Saldo, IReadOnlyList<PremioDto> Premios);

public record CanjeDto(
    int Id,
    int SocioId,
    string Socio,
    int PremioId,
    string Premio,
    int Puntos,
    EstadoCanje Estado,
    DateTime FechaSolicitud,
    DateTime? FechaResolucion,
    string? MotivoCancelacion);

public record PedirCanjeRequest([Range(1, int.MaxValue, ErrorMessage = "Elegí un premio.")] int PremioId);

public record MovimientoPuntosDto(long Id, DateOnly Fecha, int Puntos, TipoMovimientoPuntos Tipo, string Descripcion);

// ---------- Admin ----------

public record MedallaDto(int Id, TipoMedalla Tipo, string Nombre, string Descripcion, int Umbral, int Puntos, bool Activa, int Ganadas);

public record GuardarMedallaRequest(
    TipoMedalla Tipo,
    [Required(ErrorMessage = "El nombre es obligatorio."), StringLength(60, ErrorMessage = "El nombre puede tener hasta 60 caracteres.")] string Nombre,
    [Required(ErrorMessage = "La descripción es obligatoria."), StringLength(200, ErrorMessage = "La descripción puede tener hasta 200 caracteres.")] string Descripcion,
    [Range(1, 10000, ErrorMessage = "El umbral tiene que ser entre 1 y 10.000.")] int Umbral,
    [Range(0, 10000, ErrorMessage = "Los puntos tienen que ser entre 0 y 10.000.")] int Puntos,
    bool Activa = true);

public record DesafioDto(
    int Id,
    string Nombre,
    string? Descripcion,
    TipoDesafio Tipo,
    int Meta,
    DateOnly FechaInicio,
    DateOnly FechaFin,
    int PuntosPremio,
    bool Activo,
    EstadoDesafio Estado,
    int Cumplidos);

public record GuardarDesafioRequest(
    [Required(ErrorMessage = "El nombre es obligatorio."), StringLength(80, ErrorMessage = "El nombre puede tener hasta 80 caracteres.")] string Nombre,
    [StringLength(300, ErrorMessage = "La descripción puede tener hasta 300 caracteres.")] string? Descripcion,
    TipoDesafio Tipo,
    [Range(1, 1000, ErrorMessage = "La meta tiene que ser entre 1 y 1.000.")] int Meta,
    DateOnly FechaInicio,
    DateOnly FechaFin,
    [Range(0, 10000, ErrorMessage = "Los puntos tienen que ser entre 0 y 10.000.")] int PuntosPremio,
    bool Activo = true);

public record CumplidoDesafioDto(int SocioId, string Socio, DateOnly Fecha);

public record GuardarPremioRequest(
    [Required(ErrorMessage = "El nombre es obligatorio."), StringLength(80, ErrorMessage = "El nombre puede tener hasta 80 caracteres.")] string Nombre,
    [StringLength(300, ErrorMessage = "La descripción puede tener hasta 300 caracteres.")] string? Descripcion,
    [Range(1, 100000, ErrorMessage = "El costo tiene que ser entre 1 y 100.000 puntos.")] int CostoPuntos,
    [Range(0, 100000, ErrorMessage = "El stock no puede ser negativo.")] int? Stock,
    bool Activo = true);

public record CancelarCanjeRequest(
    [Required(ErrorMessage = "Contá por qué se cancela."), StringLength(300, MinimumLength = 3, ErrorMessage = "El motivo tiene que tener entre 3 y 300 caracteres.")] string Motivo);

/// <summary>Resumen para la ficha del socio (admin) y la del alumno (profesor, sin puntos ni canjes).</summary>
public record GamificacionSocioDto(
    int? Saldo,
    int? PuntosMes,
    RachaDto Racha,
    IReadOnlyList<MedallaGanadaDto> Medallas);

public record MedallaGanadaDto(int MedallaId, string Nombre, string Descripcion, DateOnly Fecha, int Veces);
