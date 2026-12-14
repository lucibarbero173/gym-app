namespace GymApp.Api.Models;

public class Profesor
{
    public int Id { get; set; }

    public Guid UsuarioId { get; set; }
    public ApplicationUser Usuario { get; set; } = null!;

    public string Nombre { get; set; } = string.Empty;
    public string Apellido { get; set; } = string.Empty;
    public string Dni { get; set; } = string.Empty;
    public string? Telefono { get; set; }
    public string? Especialidad { get; set; }

    /// <summary>Borrado lógico: un profesor inactivo no puede iniciar sesión ni editar rutinas.</summary>
    public bool Activo { get; set; } = true;

    /// <summary>Momento del alta, en UTC.</summary>
    public DateTime FechaAlta { get; set; }

    public List<HorarioProfesor> Horarios { get; set; } = [];
}

/// <summary>Franja semanal en la que el profesor está en el gimnasio (turno).</summary>
public class HorarioProfesor
{
    public int Id { get; set; }
    public int ProfesorId { get; set; }
    public Profesor Profesor { get; set; } = null!;

    public DiaSemana Dia { get; set; }
    public TimeOnly Desde { get; set; }
    public TimeOnly Hasta { get; set; }

    /// <summary>Qué hace en esa franja (Sala de musculación, Funcional...).</summary>
    public string? Actividad { get; set; }
}

/// <summary>Días de la semana empezando por el lunes (0), como se usan en Argentina.</summary>
public enum DiaSemana
{
    Lunes,
    Martes,
    Miercoles,
    Jueves,
    Viernes,
    Sabado,
    Domingo
}

public static class DiasSemana
{
    public static DiaSemana De(DayOfWeek dia) => (DiaSemana)(((int)dia + 6) % 7);

    /// <summary>Varios días guardados en un entero (un bit por día).</summary>
    public static int AMascara(IEnumerable<DiaSemana> dias) => dias.Aggregate(0, (m, d) => m | (1 << (int)d));

    public static List<DiaSemana> DeMascara(int mascara) =>
        Enum.GetValues<DiaSemana>().Where(d => (mascara & (1 << (int)d)) != 0).ToList();

    public static bool Contiene(int mascara, DiaSemana dia) => (mascara & (1 << (int)dia)) != 0;
}
