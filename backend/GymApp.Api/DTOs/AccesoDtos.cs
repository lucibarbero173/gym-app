using System.ComponentModel.DataAnnotations;
using GymApp.Api.Models;

namespace GymApp.Api.DTOs;

public enum TipoResultadoAcceso
{
    Entrada,
    Salida,
    Rechazado
}

/// <summary>Estado de acceso de un socio: si puede entrar y por qué no, más avisos que no bloquean.</summary>
public record EvaluacionAccesoDto(
    bool Permitido,
    IReadOnlyList<string> Motivos,
    IReadOnlyList<string> Avisos,
    string? PlanNombre,
    DateOnly? Vencimiento,
    int? DiasRestantes,
    int? AccesosUsados,
    int? AccesosTotales);

/// <summary>Respuesta al lector: lo que se muestra en pantalla después de escanear.</summary>
public record ResultadoAccesoDto(
    TipoResultadoAcceso Tipo,
    bool Permitido,
    string? SocioNombre,
    IReadOnlyList<string> Motivos,
    IReadOnlyList<string> Avisos,
    EvaluacionAccesoDto? Evaluacion,
    int Adentro);

public record AccesoQrRequest([Required(ErrorMessage = "Falta el código QR."), MaxLength(200)] string Token);

public record AccesoDniRequest(
    [Required(ErrorMessage = "Ingresá el DNI."), RegularExpression(@"^\d{6,10}$", ErrorMessage = "El DNI debe tener solo números.")] string Dni);

public record AccesoManualRequest(
    [Required(ErrorMessage = "Indicá el motivo del ingreso manual."), MaxLength(300)] string Motivo);

public record OcupacionDto(int Adentro, int Capacidad);

public record QrSocioDto(string Token, DateTime ExpiraUtc, int ValidezSegundos, EvaluacionAccesoDto Estado);

public record AsistenciaDto(
    long Id,
    int SocioId,
    string SocioNombre,
    string SocioDni,
    DateTime FechaEntrada,
    DateTime? FechaSalida,
    bool SalidaAutomatica,
    MetodoAcceso Metodo,
    string? Dispositivo,
    int? MinutosAdentro);

public record IntentoAccesoDto(long Id, DateTime Fecha, MetodoAcceso Metodo, int? SocioId, string? SocioNombre, string? DniIngresado, string? Dispositivo, string Motivos);

public record MisAsistenciasDto(int VisitasEsteMes, int? AccesosUsados, int? AccesosTotales, IReadOnlyList<AsistenciaDto> Items);

/// <summary>Visitas promedio por día de la semana (0 = lunes) y hora local.</summary>
public record CeldaConcurrenciaDto(int DiaSemana, int Hora, double Promedio);

public record ConcurrenciaDto(int Semanas, IReadOnlyList<CeldaConcurrenciaDto> Celdas);

public record CambiarAptoRequest(DateOnly? Vencimiento);

// ----- Dispositivos -----

public record DispositivoDto(int Id, string Nombre, bool Activo, DateTime FechaAlta, DateTime? UltimaConexion);

/// <summary>Se devuelve una sola vez al crear o regenerar: el token no se puede volver a ver.</summary>
public record DispositivoCreadoDto(DispositivoDto Dispositivo, string Token);

public record CrearDispositivoRequest([Required(ErrorMessage = "Poné un nombre (por ejemplo, Molinete entrada)."), MaxLength(100)] string Nombre);

public record KioscoDto(string Nombre);
