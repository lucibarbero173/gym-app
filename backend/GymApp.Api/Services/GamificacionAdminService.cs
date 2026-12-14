using GymApp.Api.Data;
using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services.Common;
using Microsoft.EntityFrameworkCore;

namespace GymApp.Api.Services;

/// <summary>Configuración de la gamificación (medallas, desafíos, premios) y gestión de los canjes. Solo admin.</summary>
public interface IGamificacionAdminService
{
    Task<IReadOnlyList<MedallaDto>> MedallasAsync();
    Task<MedallaDto> CrearMedallaAsync(GuardarMedallaRequest request);
    Task<MedallaDto> EditarMedallaAsync(int id, GuardarMedallaRequest request);

    Task<IReadOnlyList<DesafioDto>> DesafiosAsync();
    Task<DesafioDto> CrearDesafioAsync(GuardarDesafioRequest request);
    Task<DesafioDto> EditarDesafioAsync(int id, GuardarDesafioRequest request);
    Task<IReadOnlyList<CumplidoDesafioDto>> CumplidosAsync(int desafioId);

    Task<IReadOnlyList<PremioDto>> PremiosAsync();
    Task<PremioDto> CrearPremioAsync(GuardarPremioRequest request);
    Task<PremioDto> EditarPremioAsync(int id, GuardarPremioRequest request);

    Task<IReadOnlyList<CanjeDto>> CanjesAsync(EstadoCanje? estado);
    Task<CanjeDto> EntregarCanjeAsync(int id);
    Task<CanjeDto> CancelarCanjeAsync(int id, string motivo);
}

public class GamificacionAdminService(
    AppDbContext db,
    IGamificacionService gamificacion,
    INotificacionService notificaciones,
    IHistorialService historial,
    IUsuarioActual usuarioActual,
    IReloj reloj) : IGamificacionAdminService
{
    // ---------- Medallas ----------

    /// <summary>Ordenadas por tipo (en el orden del enum, no alfabético) y umbral.</summary>
    public async Task<IReadOnlyList<MedallaDto>> MedallasAsync() =>
        (await db.Medallas.AsNoTracking()
            .Select(m => new MedallaDto(m.Id, m.Tipo, m.Nombre, m.Descripcion, m.Umbral, m.Puntos, m.Activa,
                db.MedallasSocios.Count(x => x.MedallaId == m.Id)))
            .ToListAsync())
        .OrderBy(m => m.Tipo).ThenBy(m => m.Umbral).ToList();

    private async Task<MedallaDto> MedallaAsync(int id) => (await MedallasAsync()).First(m => m.Id == id);

    private async Task ValidarMedallaAsync(GuardarMedallaRequest r, int? id)
    {
        if (!Enum.IsDefined(r.Tipo)) throw new ReglaNegocioException("El tipo de medalla no es válido.");
        var nombre = r.Nombre.Trim();
        if (await db.Medallas.AnyAsync(m => m.Id != id && m.Nombre.ToLower() == nombre.ToLower()))
            throw new ReglaNegocioException("Ya hay una medalla con ese nombre.");
        if (await db.Medallas.AnyAsync(m => m.Id != id && m.Tipo == r.Tipo && m.Umbral == r.Umbral))
            throw new ReglaNegocioException("Ya hay una medalla de ese tipo con el mismo umbral.");
    }

    public async Task<MedallaDto> CrearMedallaAsync(GuardarMedallaRequest request)
    {
        await ValidarMedallaAsync(request, null);
        var medalla = new Medalla
        {
            Tipo = request.Tipo, Nombre = request.Nombre.Trim(), Descripcion = request.Descripcion.Trim(),
            Umbral = request.Umbral, Puntos = request.Puntos, Activa = request.Activa
        };
        db.Medallas.Add(medalla);
        await db.SaveChangesAsync();
        historial.Registrar(nameof(Medalla), medalla.Id, "Alta", $"Medalla \"{medalla.Nombre}\" ({medalla.Tipo}, umbral {medalla.Umbral}, {medalla.Puntos} puntos).");
        await db.SaveChangesAsync();
        return await MedallaAsync(medalla.Id);
    }

    /// <summary>El tipo no se cambia. Las ya ganadas se conservan aunque cambie el umbral.</summary>
    public async Task<MedallaDto> EditarMedallaAsync(int id, GuardarMedallaRequest request)
    {
        var medalla = await db.Medallas.FirstOrDefaultAsync(m => m.Id == id) ?? throw new NoEncontradoException("La medalla no existe.");
        if (request.Tipo != medalla.Tipo) throw new ReglaNegocioException("El tipo de una medalla no se puede cambiar: creá una nueva.");
        await ValidarMedallaAsync(request, id);

        var antes = $"\"{medalla.Nombre}\", umbral {medalla.Umbral}, {medalla.Puntos} puntos, {(medalla.Activa ? "activa" : "inactiva")}";
        medalla.Nombre = request.Nombre.Trim();
        medalla.Descripcion = request.Descripcion.Trim();
        medalla.Umbral = request.Umbral;
        medalla.Puntos = request.Puntos;
        medalla.Activa = request.Activa;
        var despues = $"\"{medalla.Nombre}\", umbral {medalla.Umbral}, {medalla.Puntos} puntos, {(medalla.Activa ? "activa" : "inactiva")}";
        if (antes != despues) historial.Registrar(nameof(Medalla), medalla.Id, "Edicion", $"{antes} → {despues}");
        await db.SaveChangesAsync();
        return await MedallaAsync(id);
    }

    // ---------- Desafíos ----------

    public async Task<IReadOnlyList<DesafioDto>> DesafiosAsync()
    {
        var hoy = reloj.Hoy;
        var lista = await db.Desafios.AsNoTracking()
            .Select(d => new { Desafio = d, Cumplidos = d.Cumplidos.Count })
            .ToListAsync();
        return lista
            .Select(x => ADto(x.Desafio, x.Cumplidos, hoy))
            .OrderBy(d => d.Activo ? 0 : 1).ThenBy(d => d.Estado).ThenByDescending(d => d.FechaInicio)
            .ToList();
    }

    private static DesafioDto ADto(Desafio d, int cumplidos, DateOnly hoy) =>
        new(d.Id, d.Nombre, d.Descripcion, d.Tipo, d.Meta, d.FechaInicio, d.FechaFin, d.PuntosPremio, d.Activo,
            GamificacionService.EstadoDe(d, hoy), cumplidos);

    private static void ValidarDesafio(GuardarDesafioRequest r)
    {
        if (!Enum.IsDefined(r.Tipo)) throw new ReglaNegocioException("El tipo de desafío no es válido.");
        if (r.FechaFin < r.FechaInicio) throw new ReglaNegocioException("La fecha de fin no puede ser anterior a la de inicio.");
        var dias = r.FechaFin.DayNumber - r.FechaInicio.DayNumber + 1;
        if (dias > 366) throw new ReglaNegocioException("Un desafío puede durar hasta un año.");
        if (r.Meta > dias) throw new ReglaNegocioException($"La meta no puede ser mayor que los días del desafío ({dias}): se cuenta un día por vez.");
    }

    public async Task<DesafioDto> CrearDesafioAsync(GuardarDesafioRequest request)
    {
        ValidarDesafio(request);
        if (request.FechaFin < reloj.Hoy) throw new ReglaNegocioException("El desafío ya habría terminado: revisá las fechas.");
        var desafio = new Desafio
        {
            Nombre = request.Nombre.Trim(), Descripcion = Limpiar(request.Descripcion), Tipo = request.Tipo, Meta = request.Meta,
            FechaInicio = request.FechaInicio, FechaFin = request.FechaFin, PuntosPremio = request.PuntosPremio,
            Activo = request.Activo, FechaCreacion = reloj.AhoraUtc
        };
        db.Desafios.Add(desafio);
        await db.SaveChangesAsync();
        historial.Registrar(nameof(Desafio), desafio.Id, "Alta",
            $"Desafío \"{desafio.Nombre}\": {desafio.Meta} {(desafio.Tipo == TipoDesafio.Visitas ? "visitas" : "entrenamientos")} del {desafio.FechaInicio:dd/MM/yyyy} al {desafio.FechaFin:dd/MM/yyyy}, {desafio.PuntosPremio} puntos.");
        await db.SaveChangesAsync();
        // Si ya empezó, los que ya lo cumplen lo ganan en el próximo proceso; lo adelantamos.
        if (desafio.Activo && desafio.FechaInicio <= reloj.Hoy) await gamificacion.ProcesarTodosAsync();
        return ADto(desafio, await db.DesafiosCumplidos.CountAsync(c => c.DesafioId == desafio.Id), reloj.Hoy);
    }

    /// <summary>
    /// Si alguien ya lo cumplió, no se cambian el tipo, la meta ni el inicio (sería injusto para los que ya ganaron);
    /// sí el nombre, la descripción, el fin (para extenderlo) y si está activo.
    /// </summary>
    public async Task<DesafioDto> EditarDesafioAsync(int id, GuardarDesafioRequest request)
    {
        var desafio = await db.Desafios.FirstOrDefaultAsync(d => d.Id == id) ?? throw new NoEncontradoException("El desafío no existe.");
        ValidarDesafio(request);
        var cumplidos = await db.DesafiosCumplidos.CountAsync(c => c.DesafioId == id);
        if (cumplidos > 0 && (request.Tipo != desafio.Tipo || request.Meta != desafio.Meta || request.FechaInicio != desafio.FechaInicio
            || request.PuntosPremio != desafio.PuntosPremio || request.FechaFin < desafio.FechaFin))
            throw new ReglaNegocioException("Ya hay socios que lo cumplieron: solo se puede cambiar el nombre, la descripción, extender el fin o desactivarlo.");

        var antes = Resumen(desafio);
        desafio.Nombre = request.Nombre.Trim();
        desafio.Descripcion = Limpiar(request.Descripcion);
        desafio.Tipo = request.Tipo;
        desafio.Meta = request.Meta;
        desafio.FechaInicio = request.FechaInicio;
        desafio.FechaFin = request.FechaFin;
        desafio.PuntosPremio = request.PuntosPremio;
        desafio.Activo = request.Activo;
        var despues = Resumen(desafio);
        if (antes != despues) historial.Registrar(nameof(Desafio), desafio.Id, "Edicion", $"{antes} → {despues}");
        await db.SaveChangesAsync();
        if (desafio.Activo && desafio.FechaInicio <= reloj.Hoy) await gamificacion.ProcesarTodosAsync();
        return ADto(desafio, await db.DesafiosCumplidos.CountAsync(c => c.DesafioId == id), reloj.Hoy);
    }

    private static string Resumen(Desafio d) =>
        $"\"{d.Nombre}\", {d.Meta} {(d.Tipo == TipoDesafio.Visitas ? "visitas" : "entrenamientos")}, {d.FechaInicio:dd/MM/yyyy}–{d.FechaFin:dd/MM/yyyy}, {d.PuntosPremio} puntos, {(d.Activo ? "activo" : "inactivo")}";

    public async Task<IReadOnlyList<CumplidoDesafioDto>> CumplidosAsync(int desafioId)
    {
        if (!await db.Desafios.AnyAsync(d => d.Id == desafioId)) throw new NoEncontradoException("El desafío no existe.");
        return await db.DesafiosCumplidos.AsNoTracking().Where(c => c.DesafioId == desafioId)
            .OrderBy(c => c.Fecha).ThenBy(c => c.Socio.Apellido)
            .Select(c => new CumplidoDesafioDto(c.SocioId, c.Socio.Nombre + " " + c.Socio.Apellido, c.Fecha))
            .ToListAsync();
    }

    // ---------- Premios ----------

    public async Task<IReadOnlyList<PremioDto>> PremiosAsync() =>
        await db.Premios.AsNoTracking()
            .OrderBy(p => p.Activo ? 0 : 1).ThenBy(p => p.CostoPuntos)
            .Select(p => new PremioDto(p.Id, p.Nombre, p.Descripcion, p.CostoPuntos, p.Stock, p.Activo))
            .ToListAsync();

    private async Task ValidarPremioAsync(GuardarPremioRequest r, int? id)
    {
        var nombre = r.Nombre.Trim();
        if (await db.Premios.AnyAsync(p => p.Id != id && p.Activo && p.Nombre.ToLower() == nombre.ToLower()))
            throw new ReglaNegocioException("Ya hay un premio activo con ese nombre.");
    }

    public async Task<PremioDto> CrearPremioAsync(GuardarPremioRequest request)
    {
        await ValidarPremioAsync(request, null);
        var premio = new Premio
        {
            Nombre = request.Nombre.Trim(), Descripcion = Limpiar(request.Descripcion), CostoPuntos = request.CostoPuntos,
            Stock = request.Stock, Activo = request.Activo
        };
        db.Premios.Add(premio);
        await db.SaveChangesAsync();
        historial.Registrar(nameof(Premio), premio.Id, "Alta", $"Premio \"{premio.Nombre}\" por {premio.CostoPuntos} puntos{StockTexto(premio)}.");
        await db.SaveChangesAsync();
        return new PremioDto(premio.Id, premio.Nombre, premio.Descripcion, premio.CostoPuntos, premio.Stock, premio.Activo);
    }

    public async Task<PremioDto> EditarPremioAsync(int id, GuardarPremioRequest request)
    {
        var premio = await db.Premios.FirstOrDefaultAsync(p => p.Id == id) ?? throw new NoEncontradoException("El premio no existe.");
        await ValidarPremioAsync(request, id);
        var antes = $"\"{premio.Nombre}\", {premio.CostoPuntos} puntos{StockTexto(premio)}, {(premio.Activo ? "activo" : "inactivo")}";
        premio.Nombre = request.Nombre.Trim();
        premio.Descripcion = Limpiar(request.Descripcion);
        premio.CostoPuntos = request.CostoPuntos;
        premio.Stock = request.Stock;
        premio.Activo = request.Activo;
        var despues = $"\"{premio.Nombre}\", {premio.CostoPuntos} puntos{StockTexto(premio)}, {(premio.Activo ? "activo" : "inactivo")}";
        if (antes != despues) historial.Registrar(nameof(Premio), premio.Id, "Edicion", $"{antes} → {despues}");
        await db.SaveChangesAsync();
        return new PremioDto(premio.Id, premio.Nombre, premio.Descripcion, premio.CostoPuntos, premio.Stock, premio.Activo);
    }

    private static string StockTexto(Premio p) => p.Stock is null ? "" : $", stock {p.Stock}";

    // ---------- Canjes ----------

    public async Task<IReadOnlyList<CanjeDto>> CanjesAsync(EstadoCanje? estado)
    {
        var query = db.Canjes.AsQueryable();
        if (estado is not null) query = query.Where(c => c.Estado == estado);
        return await GamificacionService.ConsultaCanjes(query
                .OrderBy(c => c.Estado == EstadoCanje.Pendiente ? 0 : 1).ThenByDescending(c => c.FechaSolicitud).Take(200))
            .ToListAsync();
    }

    private async Task<Canje> PendienteAsync(int id)
    {
        var canje = await db.Canjes.Include(c => c.Premio).Include(c => c.Socio).FirstOrDefaultAsync(c => c.Id == id)
            ?? throw new NoEncontradoException("El canje no existe.");
        if (canje.Estado != EstadoCanje.Pendiente)
            throw new ReglaNegocioException(canje.Estado == EstadoCanje.Entregado ? "Ese canje ya se entregó." : "Ese canje está cancelado.");
        return canje;
    }

    public async Task<CanjeDto> EntregarCanjeAsync(int id)
    {
        var canje = await PendienteAsync(id);
        canje.Estado = EstadoCanje.Entregado;
        canje.FechaResolucion = reloj.AhoraUtc;
        canje.ResueltoPorId = usuarioActual.Id;
        historial.Registrar(nameof(Canje), canje.Id, "Entregado", $"Entregó \"{canje.Premio.Nombre}\" ({canje.Puntos} puntos).", canje.SocioId);
        await notificaciones.AgregarAsync([new NuevaNotificacion(canje.Socio.UsuarioId, TipoNotificacion.CanjeEntregado,
            "Canje entregado", $"Ya tenés tu premio: {canje.Premio.Nombre}. ¡Que lo disfrutes!", "/socio/logros", $"CanjeEntregado:{canje.Id}")]);
        await db.SaveChangesAsync();
        await notificaciones.ResolverAsync(GamificacionService.ClaveAvisoCanje(canje.Id));
        return await GamificacionService.ConsultaCanjes(db.Canjes.Where(c => c.Id == id)).FirstAsync();
    }

    public async Task<CanjeDto> CancelarCanjeAsync(int id, string motivo)
    {
        var canje = await PendienteAsync(id);
        motivo = motivo.Trim();
        GamificacionService.Devolver(db, canje, reloj, usuarioActual.Id, motivo);
        historial.Registrar(nameof(Canje), canje.Id, "Cancelado",
            $"Canceló el canje de \"{canje.Premio.Nombre}\" y devolvió {canje.Puntos} puntos. Motivo: {motivo}", canje.SocioId);
        await notificaciones.AgregarAsync([new NuevaNotificacion(canje.Socio.UsuarioId, TipoNotificacion.CanjeCancelado,
            "Canje cancelado", $"Se canceló tu canje de {canje.Premio.Nombre} y te devolvimos {canje.Puntos} puntos. Motivo: {motivo}",
            "/socio/logros", $"CanjeCancelado:{canje.Id}")]);
        await db.SaveChangesAsync();
        await notificaciones.ResolverAsync(GamificacionService.ClaveAvisoCanje(canje.Id));
        return await GamificacionService.ConsultaCanjes(db.Canjes.Where(c => c.Id == id)).FirstAsync();
    }

    private static string? Limpiar(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
