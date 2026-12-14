namespace GymApp.Api.Services.Common;

/// <summary>Dato inválido o regla de negocio incumplida → 400.</summary>
public class ReglaNegocioException(string message, IDictionary<string, string[]>? errores = null) : Exception(message)
{
    public IDictionary<string, string[]>? Errores { get; } = errores;
}

/// <summary>El recurso no existe → 404.</summary>
public class NoEncontradoException(string message) : Exception(message);

/// <summary>El usuario no tiene permiso sobre el recurso → 403.</summary>
public class SinPermisoException(string message) : Exception(message);
