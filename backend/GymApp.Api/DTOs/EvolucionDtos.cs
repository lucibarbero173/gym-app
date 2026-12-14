using GymApp.Api.Models;

namespace GymApp.Api.DTOs;

// ---------- Mediciones ----------

public record MedicionDto(
    int Id,
    DateOnly Fecha,
    decimal? Peso,
    decimal? Cintura,
    decimal? Cadera,
    decimal? Pecho,
    decimal? Brazo,
    decimal? Pierna,
    string? Nota);

/// <summary>Peso en kg y medidas en cm. Todos opcionales, pero tiene que venir al menos uno.</summary>
public record GuardarMedicionRequest(
    DateOnly Fecha,
    decimal? Peso,
    decimal? Cintura,
    decimal? Cadera,
    decimal? Pecho,
    decimal? Brazo,
    decimal? Pierna,
    string? Nota);

/// <summary>Último valor de cada medida dentro del mes (para la comparación mensual).</summary>
public record MesEvolucionDto(
    int Anio,
    int Mes,
    decimal? Peso,
    decimal? Cintura,
    decimal? Cadera,
    decimal? Pecho,
    decimal? Brazo,
    decimal? Pierna,
    int Mediciones);

public record EvolucionDto(IReadOnlyList<MedicionDto> Mediciones, IReadOnlyList<MesEvolucionDto> Meses);

// ---------- Fotos ----------

public record FotoDto(int Id, DateOnly Fecha, PoseFoto Pose, int Ancho, int Alto);

public record PrivacidadDto(bool CompartirFotosConProfesores);

// ---------- Aptitud física ----------

public record CertificadoDto(
    int Id,
    DateOnly Vencimiento,
    EstadoCertificado Estado,
    bool EsPdf,
    DateTime FechaSubida,
    bool SubidoPorSocio,
    DateTime? FechaRevision,
    string? MotivoRechazo);

public record CertificadoPendienteDto(
    int Id,
    int SocioId,
    string Socio,
    DateOnly Vencimiento,
    bool EsPdf,
    DateTime FechaSubida);

/// <summary>Situación del apto: SinCargar, Vigente, PorVencer o Vencido.</summary>
public record AptoDto(
    string Situacion,
    DateOnly? Vencimiento,
    CertificadoDto? Pendiente,
    IReadOnlyList<CertificadoDto> Certificados);

public record AprobarCertificadoRequest(DateOnly Vencimiento);

public record RechazarCertificadoRequest(string Motivo);

// ---------- Objetivos ----------

public record ObjetivoPesoDto(
    decimal Meta,
    decimal Inicial,
    decimal? Actual,
    /// <summary>Avance de 0 a 100.</summary>
    int Porcentaje,
    DateOnly Desde,
    DateOnly? Alcanzado);

public record ObjetivoDiasDto(
    int Meta,
    int EstaSemana,
    /// <summary>Semanas (lunes a domingo) del mes en curso, ya terminadas o la actual, en que cumplió la meta.</summary>
    int SemanasCumplidasMes,
    int SemanasMes);

public record LogroDto(string Descripcion, DateOnly Fecha);

public record ObjetivosDto(ObjetivoPesoDto? Peso, ObjetivoDiasDto? Dias, IReadOnlyList<LogroDto> Logros);

/// <summary>Null en un campo = quitar ese objetivo.</summary>
public record GuardarObjetivosRequest(decimal? PesoMeta, int? DiasPorSemana);

// ---------- Dashboard ----------

public record PesoResumenDto(decimal Actual, DateOnly Fecha, decimal? Diferencia, DateOnly? ComparadoCon);

public record DashboardSocioDto(
    int DiasEntrenadosMes,
    int DiasEntrenadosMesAnterior,
    /// <summary>Días del mes en que vino o registró un entrenamiento (para el mini calendario).</summary>
    IReadOnlyList<DateOnly> DiasDelMes,
    int MinutosMes,
    /// <summary>Estimación: MET × kg × horas.</summary>
    int CaloriasEstimadas,
    /// <summary>True si se estimó con el peso de referencia porque no cargó el suyo.</summary>
    bool CaloriasConPesoReferencia,
    PesoResumenDto? Peso,
    AptoDto Apto,
    ObjetivosDto Objetivos);

// ---------- Formularios de subida (multipart) ----------

public record SubirFotoForm(IFormFile Archivo, DateOnly? Fecha, PoseFoto Pose);

public record SubirCertificadoForm(IFormFile Archivo, DateOnly Vencimiento);
