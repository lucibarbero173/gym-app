using GymApp.Api.Data;
using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services.Common;
using Microsoft.EntityFrameworkCore;

namespace GymApp.Api.Services;

public interface IResumenService
{
    Task<ResumenAdminDto> ObtenerAsync();
    Task<IReadOnlyList<EvolucionMesDto>> ObtenerEvolucionAsync(int meses);
}

public class ResumenService(AppDbContext db, IMembresiaService membresias, IReloj reloj) : IResumenService
{
    public async Task<ResumenAdminDto> ObtenerAsync()
    {
        var hoy = reloj.Hoy;
        var inicioMesUtc = reloj.InicioDelDiaUtc(new DateOnly(hoy.Year, hoy.Month, 1));

        var porEstado = await db.Socios.GroupBy(s => s.Estado)
            .Select(g => new { Estado = g.Key, Cantidad = g.Count() })
            .ToDictionaryAsync(x => x.Estado, x => x.Cantidad);

        var cobrado = await db.Pagos
            .Where(p => p.Estado == EstadoPago.Pagado && p.Fecha >= inicioMesUtc)
            .SumAsync(p => (decimal?)p.Importe) ?? 0;

        var pendientes = await db.Pagos.CountAsync(p => p.Estado == EstadoPago.Pendiente);

        return new ResumenAdminDto(
            porEstado.GetValueOrDefault(EstadoSocio.Activo),
            porEstado.GetValueOrDefault(EstadoSocio.Suspendido),
            await membresias.ContarCuotasAsync(FiltroCuotas.Vencidas),
            await membresias.ContarCuotasAsync(FiltroCuotas.PorVencer),
            await membresias.ContarCuotasAsync(FiltroCuotas.ConDeuda),
            cobrado,
            pendientes);
    }

    /// <summary>
    /// Últimos <paramref name="meses"/> meses (incluido el actual):
    /// cobrado (pagos confirmados), socios con una membresía vigente en algún día del mes, y altas.
    /// </summary>
    public async Task<IReadOnlyList<EvolucionMesDto>> ObtenerEvolucionAsync(int meses)
    {
        meses = Math.Clamp(meses, 1, 24);
        var hoy = reloj.Hoy;
        var primero = new DateOnly(hoy.Year, hoy.Month, 1).AddMonths(-(meses - 1));
        var resultado = new List<EvolucionMesDto>(meses);

        for (var inicio = primero; inicio <= hoy; inicio = inicio.AddMonths(1))
        {
            var fin = inicio.AddMonths(1).AddDays(-1);
            var desdeUtc = reloj.InicioDelDiaUtc(inicio);
            var hastaUtc = reloj.InicioDelDiaUtc(inicio.AddMonths(1));

            var cobrado = await db.Pagos
                .Where(p => p.Estado == EstadoPago.Pagado && p.Fecha >= desdeUtc && p.Fecha < hastaUtc)
                .SumAsync(p => (decimal?)p.Importe) ?? 0;

            var activos = await db.Membresias
                .Where(m => m.Estado == EstadoMembresia.Activa && m.FechaInicio <= fin && m.FechaVencimiento >= inicio)
                .Select(m => m.SocioId).Distinct().CountAsync();

            var nuevos = await db.Socios.CountAsync(s => s.FechaInscripcion >= desdeUtc && s.FechaInscripcion < hastaUtc);

            resultado.Add(new EvolucionMesDto(inicio.ToString("yyyy-MM"), cobrado, activos, nuevos));
        }
        return resultado;
    }
}
