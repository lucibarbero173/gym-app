namespace GymApp.Api.DTOs;

public record ResumenAdminDto(
    int SociosActivos,
    int SociosSuspendidos,
    int CuotasVencidas,
    int CuotasPorVencer,
    int SociosConDeuda,
    decimal CobradoMes,
    int PagosPendientes);

/// <summary>Un mes de la evolución del gimnasio. Mes en formato "yyyy-MM".</summary>
public record EvolucionMesDto(string Mes, decimal Cobrado, int SociosActivos, int SociosNuevos);
