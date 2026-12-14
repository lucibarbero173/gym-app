using System.Globalization;
using GymApp.Api.Data;
using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services.Common;
using Microsoft.EntityFrameworkCore;

namespace GymApp.Api.Services;

public interface IPagoService
{
    Task<IReadOnlyList<PagoDto>> ListarDeMembresiaAsync(int membresiaId);
    Task<IReadOnlyList<PagoDto>> ListarDeSocioAsync(int socioId);
    Task<ListadoPagosDto> ListarAsync(DateOnly? desde, DateOnly? hasta, MedioPago? medio, EstadoPago? estado);
    Task<PagoDto> RegistrarAsync(int membresiaId, RegistrarPagoRequest request);
    Task<PagoDto> ConfirmarAsync(int id);
    Task<PagoDto> AnularAsync(int id, AnularPagoRequest request);
}

public class PagoService(
    AppDbContext db,
    IHistorialService historial,
    IUsuarioActual usuarioActual,
    IReloj reloj) : IPagoService
{
    private static readonly CultureInfo Ar = CultureInfo.GetCultureInfo("es-AR");

    public async Task<IReadOnlyList<PagoDto>> ListarDeMembresiaAsync(int membresiaId)
    {
        if (!await db.Membresias.AnyAsync(m => m.Id == membresiaId))
            throw new NoEncontradoException("La membresía no existe.");
        return await Proyectar(db.Pagos.Where(p => p.MembresiaId == membresiaId).OrderByDescending(p => p.Fecha)).ToListAsync();
    }

    public async Task<IReadOnlyList<PagoDto>> ListarDeSocioAsync(int socioId)
    {
        if (!await db.Socios.AnyAsync(s => s.Id == socioId))
            throw new NoEncontradoException("El socio no existe.");
        return await Proyectar(db.Pagos.Where(p => p.Membresia.SocioId == socioId).OrderByDescending(p => p.Fecha)).ToListAsync();
    }

    public async Task<ListadoPagosDto> ListarAsync(DateOnly? desde, DateOnly? hasta, MedioPago? medio, EstadoPago? estado)
    {
        var hoy = reloj.Hoy;
        var d = desde ?? new DateOnly(hoy.Year, hoy.Month, 1);
        var h = hasta ?? hoy;
        if (h < d) throw new ReglaNegocioException("La fecha 'hasta' no puede ser anterior a 'desde'.");

        var desdeUtc = reloj.InicioDelDiaUtc(d);
        var hastaUtc = reloj.InicioDelDiaUtc(h.AddDays(1));

        var query = db.Pagos.Where(p => p.Fecha >= desdeUtc && p.Fecha < hastaUtc);
        if (medio is not null) query = query.Where(p => p.MedioPago == medio);
        if (estado is not null) query = query.Where(p => p.Estado == estado);

        var items = await Proyectar(query.OrderByDescending(p => p.Fecha)).ToListAsync();
        return new ListadoPagosDto(
            items,
            items.Where(p => p.Estado == EstadoPago.Pagado).Sum(p => p.Importe),
            items.Where(p => p.Estado == EstadoPago.Pendiente).Sum(p => p.Importe));
    }

    public async Task<PagoDto> RegistrarAsync(int membresiaId, RegistrarPagoRequest request)
    {
        var membresia = await db.Membresias.Include(m => m.Plan).FirstOrDefaultAsync(m => m.Id == membresiaId)
            ?? throw new NoEncontradoException("La membresía no existe.");
        if (membresia.Estado == EstadoMembresia.Cancelada)
            throw new ReglaNegocioException("No se pueden registrar pagos en una membresía cancelada.");

        var comprometido = await db.Pagos
            .Where(p => p.MembresiaId == membresiaId && p.Estado != EstadoPago.Anulado)
            .SumAsync(p => (decimal?)p.Importe) ?? 0;
        var disponible = membresia.Precio - comprometido;
        if (disponible <= 0)
            throw new ReglaNegocioException("La membresía ya está paga (o tiene pagos pendientes de confirmar por el total).");
        if (request.Importe > disponible)
            throw new ReglaNegocioException($"El importe supera el saldo de la cuota ({M(disponible)}).");

        var pago = new Pago
        {
            MembresiaId = membresiaId,
            Importe = request.Importe,
            Fecha = reloj.AhoraUtc,
            MedioPago = request.MedioPago!.Value,
            Estado = request.Pendiente ? EstadoPago.Pendiente : EstadoPago.Pagado,
            Observaciones = string.IsNullOrWhiteSpace(request.Observaciones) ? null : request.Observaciones.Trim(),
            RegistradoPorId = usuarioActual.Id
        };
        db.Pagos.Add(pago);
        await db.SaveChangesAsync();

        historial.Registrar(nameof(Pago), pago.Id, "Alta",
            $"Pago de {M(pago.Importe)} en {pago.MedioPago} ({pago.Estado}) para la membresía {membresia.Plan.Nombre} que vence el {membresia.FechaVencimiento:dd/MM/yyyy}.",
            membresia.SocioId);
        await db.SaveChangesAsync();

        return await ObtenerAsync(pago.Id);
    }

    public async Task<PagoDto> ConfirmarAsync(int id)
    {
        var pago = await BuscarAsync(id);
        if (pago.Estado != EstadoPago.Pendiente)
            throw new ReglaNegocioException($"Solo se pueden confirmar pagos pendientes (este está {pago.Estado}).");

        pago.Estado = EstadoPago.Pagado;
        historial.Registrar(nameof(Pago), pago.Id, "Confirmacion", $"Pago de {M(pago.Importe)} confirmado.", pago.Membresia.SocioId);
        await db.SaveChangesAsync();
        return await ObtenerAsync(id);
    }

    public async Task<PagoDto> AnularAsync(int id, AnularPagoRequest request)
    {
        var pago = await BuscarAsync(id);
        if (pago.Estado == EstadoPago.Anulado)
            throw new ReglaNegocioException("El pago ya está anulado.");

        var estadoAnterior = pago.Estado;
        pago.Estado = EstadoPago.Anulado;
        pago.MotivoAnulacion = request.Motivo.Trim();
        historial.Registrar(nameof(Pago), pago.Id, "Anulacion",
            $"Pago de {M(pago.Importe)} ({estadoAnterior}) anulado. Motivo: {pago.MotivoAnulacion}", pago.Membresia.SocioId);
        await db.SaveChangesAsync();
        return await ObtenerAsync(id);
    }

    private async Task<Pago> BuscarAsync(int id) =>
        await db.Pagos.Include(p => p.Membresia).FirstOrDefaultAsync(p => p.Id == id)
        ?? throw new NoEncontradoException("El pago no existe.");

    private async Task<PagoDto> ObtenerAsync(int id) =>
        await Proyectar(db.Pagos.Where(p => p.Id == id)).FirstAsync();

    private static IQueryable<PagoDto> Proyectar(IQueryable<Pago> query) =>
        query.AsNoTracking().Select(p => new PagoDto(
            p.Id, p.MembresiaId, p.Membresia.SocioId,
            p.Membresia.Socio.Nombre + " " + p.Membresia.Socio.Apellido,
            p.Membresia.Plan.Nombre,
            p.Importe, p.Fecha, p.MedioPago, p.Estado, p.Observaciones, p.MotivoAnulacion,
            p.RegistradoPor != null ? p.RegistradoPor.Email : null));

    private static string M(decimal importe) => importe.ToString("C", Ar);
}
