namespace GymApp.Api.Models;

public enum CategoriaEquipo
{
    Cardio,
    Fuerza,
    PesoLibre,
    Accesorios,
    Otros
}

/// <summary>No se guarda: se calcula con la baja y las fallas abiertas (ver EquipamientoService.EstadoDe).</summary>
public enum EstadoEquipo
{
    Operativa,
    /// <summary>Tiene una falla abierta, pero se puede usar con cuidado.</summary>
    ConFalla,
    FueraDeServicio,
    DadaDeBaja
}

/// <summary>Una máquina, o un lote de elementos iguales (mancuernas, colchonetas) con su cantidad.</summary>
public class Equipo
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public CategoriaEquipo Categoria { get; set; }
    public string? Marca { get; set; }
    public string? Modelo { get; set; }
    public string? NumeroSerie { get; set; }
    public int Cantidad { get; set; } = 1;

    public DateOnly? FechaCompra { get; set; }

    /// <summary>Precio total de la compra (de todas las unidades).</summary>
    public decimal? PrecioCompra { get; set; }
    public DateOnly? GarantiaHasta { get; set; }
    public string? Notas { get; set; }

    /// <summary>Clave de la foto en el almacenamiento privado.</summary>
    public string? Foto { get; set; }

    /// <summary>Gasto de la compra, si se eligió cargarlo.</summary>
    public int? GastoCompraId { get; set; }
    public Gasto? GastoCompra { get; set; }

    /// <summary>Día en que se dio de baja. Null = en uso.</summary>
    public DateOnly? FechaBaja { get; set; }
    public string? MotivoBaja { get; set; }
    public DateTime FechaAlta { get; set; }

    public ICollection<FallaEquipo> Fallas { get; set; } = [];
    public ICollection<TareaMantenimiento> Tareas { get; set; } = [];
    public ICollection<MantenimientoRealizado> Mantenimientos { get; set; } = [];
}

public enum GravedadFalla
{
    /// <summary>Se puede seguir usando con cuidado.</summary>
    Leve,
    /// <summary>No se puede usar.</summary>
    Grave
}

public enum EstadoFalla
{
    Reportada,
    EnReparacion,
    Resuelta
}

/// <summary>Una falla reportada por el personal y su reparación.</summary>
public class FallaEquipo
{
    public int Id { get; set; }
    public int EquipoId { get; set; }
    public Equipo Equipo { get; set; } = null!;

    public string Descripcion { get; set; } = string.Empty;
    public GravedadFalla Gravedad { get; set; }
    public EstadoFalla Estado { get; set; } = EstadoFalla.Reportada;
    public string? Foto { get; set; }

    public DateTime FechaReporte { get; set; }
    public Guid? ReportadoPorId { get; set; }
    public ApplicationUser? ReportadoPor { get; set; }

    public DateOnly? FechaReparacion { get; set; }
    public string? Tecnico { get; set; }

    public DateOnly? FechaResolucion { get; set; }
    /// <summary>Qué se hizo para resolverla.</summary>
    public string? Trabajo { get; set; }
    public decimal? Costo { get; set; }
    public int? GastoId { get; set; }
    public Gasto? Gasto { get; set; }
}

/// <summary>Tarea de mantenimiento preventivo que se repite cada N días.</summary>
public class TareaMantenimiento
{
    public int Id { get; set; }
    public int EquipoId { get; set; }
    public Equipo Equipo { get; set; } = null!;

    public string Nombre { get; set; } = string.Empty;
    public int CadaDias { get; set; }
    public DateOnly ProximaFecha { get; set; }
    public bool Activa { get; set; } = true;

    public ICollection<MantenimientoRealizado> Realizados { get; set; } = [];
}

/// <summary>Cada vez que se hizo una tarea de mantenimiento.</summary>
public class MantenimientoRealizado
{
    public int Id { get; set; }
    public int EquipoId { get; set; }
    public Equipo Equipo { get; set; } = null!;
    public int TareaId { get; set; }
    public TareaMantenimiento Tarea { get; set; } = null!;

    public DateOnly Fecha { get; set; }
    public string? Tecnico { get; set; }
    public string? Notas { get; set; }
    public decimal? Costo { get; set; }
    public int? GastoId { get; set; }
    public Gasto? Gasto { get; set; }

    public Guid? RegistradoPorId { get; set; }
    public ApplicationUser? RegistradoPor { get; set; }
    public DateTime FechaRegistro { get; set; }
}
