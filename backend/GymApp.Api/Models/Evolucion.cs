namespace GymApp.Api.Models;

/// <summary>Peso y medidas del socio en un día. Dato de salud: solo lo ve el propio socio.</summary>
public class MedicionCorporal
{
    public int Id { get; set; }

    public int SocioId { get; set; }
    public Socio Socio { get; set; } = null!;

    /// <summary>Día de la medición (uno por día y por socio).</summary>
    public DateOnly Fecha { get; set; }

    /// <summary>Peso corporal en kg.</summary>
    public decimal? Peso { get; set; }

    // Medidas en cm.
    public decimal? Cintura { get; set; }
    public decimal? Cadera { get; set; }
    public decimal? Pecho { get; set; }
    public decimal? Brazo { get; set; }
    public decimal? Pierna { get; set; }

    public string? Nota { get; set; }

    /// <summary>Momento de la carga, en UTC.</summary>
    public DateTime FechaRegistro { get; set; }
}

public enum PoseFoto
{
    Frente,
    Perfil,
    Espalda
}

/// <summary>
/// Foto de progreso. Dato sensible: el archivo se guarda fuera de wwwroot y solo se sirve por un endpoint
/// autorizado al propio socio (o a sus profesores, si el socio lo permitió).
/// </summary>
public class FotoProgreso
{
    public int Id { get; set; }

    public int SocioId { get; set; }
    public Socio Socio { get; set; } = null!;

    public DateOnly Fecha { get; set; }
    public PoseFoto Pose { get; set; }

    /// <summary>Clave del archivo en el almacenamiento privado (JPEG re-codificado, sin metadatos).</summary>
    public string Archivo { get; set; } = string.Empty;

    /// <summary>Clave de la miniatura, para las grillas.</summary>
    public string Miniatura { get; set; } = string.Empty;

    public int Ancho { get; set; }
    public int Alto { get; set; }

    /// <summary>Momento de la subida, en UTC.</summary>
    public DateTime FechaSubida { get; set; }
}

public enum EstadoCertificado
{
    Pendiente,
    Aprobado,
    Rechazado
}

/// <summary>
/// Certificado médico de aptitud física. Lo puede subir el socio (queda Pendiente hasta que el admin lo revisa)
/// o el admin (queda Aprobado). Al aprobarse actualiza <see cref="Socio.AptoFisicoVencimiento"/>.
/// </summary>
public class CertificadoAptitud
{
    public int Id { get; set; }

    public int SocioId { get; set; }
    public Socio Socio { get; set; } = null!;

    public DateOnly Vencimiento { get; set; }
    public EstadoCertificado Estado { get; set; }

    /// <summary>Clave del archivo en el almacenamiento privado.</summary>
    public string Archivo { get; set; } = string.Empty;

    /// <summary>application/pdf o image/jpeg.</summary>
    public string ContentType { get; set; } = string.Empty;

    /// <summary>Momento de la subida, en UTC.</summary>
    public DateTime FechaSubida { get; set; }
    public Guid SubidoPorId { get; set; }
    public ApplicationUser SubidoPor { get; set; } = null!;

    /// <summary>Momento de la revisión, en UTC.</summary>
    public DateTime? FechaRevision { get; set; }
    public Guid? RevisadoPorId { get; set; }
    public ApplicationUser? RevisadoPor { get; set; }

    public string? MotivoRechazo { get; set; }
}

public enum TipoObjetivo
{
    /// <summary>Llegar a un peso corporal (bajar o subir, según el peso con el que empezó).</summary>
    PesoCorporal,

    /// <summary>Entrenar una cantidad de días por semana.</summary>
    DiasPorSemana
}

/// <summary>Objetivo personal del socio. Hay a lo sumo uno activo por tipo; los anteriores quedan como historia.</summary>
public class ObjetivoSocio
{
    public int Id { get; set; }

    public int SocioId { get; set; }
    public Socio Socio { get; set; } = null!;

    public TipoObjetivo Tipo { get; set; }

    /// <summary>Meta: kg para PesoCorporal, días para DiasPorSemana.</summary>
    public decimal Valor { get; set; }

    /// <summary>Peso con el que empezó (solo PesoCorporal): define si la meta es bajar o subir.</summary>
    public decimal? ValorInicial { get; set; }

    public DateOnly FechaInicio { get; set; }

    /// <summary>Día en que se alcanzó la meta (solo PesoCorporal; la semanal se calcula).</summary>
    public DateOnly? FechaAlcanzado { get; set; }

    public bool Activo { get; set; } = true;
}
