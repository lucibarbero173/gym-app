using System.Globalization;
using GymApp.Api.Data;
using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GymApp.Api.Services;

/// <summary>Inventario, fallas y mantenimiento preventivo de las máquinas.</summary>
public interface IEquipamientoService
{
    Task<IReadOnlyList<EquipoDto>> ListarAsync(bool incluirBajas);
    Task<EquipoDetalleDto> ObtenerAsync(int id);
    Task<EquipoDetalleDto> CrearAsync(CrearEquipoRequest request);
    Task<EquipoDetalleDto> EditarAsync(int id, GuardarEquipoRequest request);
    Task<EquipoDetalleDto> DarDeBajaAsync(int id, string motivo);
    Task<EquipoDetalleDto> ReactivarAsync(int id);
    Task SubirFotoAsync(int id, ArchivoEntrada archivo);
    Task<ArchivoSalida> AbrirFotoAsync(int id);
    Task<ResumenEquipamientoDto> ResumenAsync();

    /// <summary>Equipos en uso con sus fallas abiertas, sin datos económicos (para los profesores).</summary>
    Task<IReadOnlyList<EquipoSalaDto>> SalaAsync();

    Task<IReadOnlyList<FallaDto>> FallasAsync(bool abiertas);
    Task<FallaReportadaDto> ReportarFallaAsync(int equipoId, ReportarFallaRequest request);
    Task SubirFotoFallaAsync(int fallaId, ArchivoEntrada archivo);
    Task<ArchivoSalida> AbrirFotoFallaAsync(int fallaId);
    Task<FallaDto> IniciarReparacionAsync(int fallaId, string? tecnico);
    Task<FallaDto> ResolverFallaAsync(int fallaId, ResolverFallaRequest request);

    /// <summary>Tareas activas de los equipos en uso, de la más urgente a la más lejana.</summary>
    Task<IReadOnlyList<TareaMantenimientoDto>> TareasAsync();
    Task<TareaMantenimientoDto> CrearTareaAsync(int equipoId, GuardarTareaRequest request);
    Task<TareaMantenimientoDto> EditarTareaAsync(int tareaId, GuardarTareaRequest request);
    Task<TareaMantenimientoDto> RegistrarMantenimientoAsync(int tareaId, RegistrarMantenimientoRequest request);
}

public class EquipamientoService(
    AppDbContext db,
    IGastoService gastos,
    IHistorialService historial,
    INotificacionService notificaciones,
    IUsuarioActual usuarioActual,
    IAlmacenamientoArchivos almacenamiento,
    IProcesadorImagenes imagenes,
    IReloj reloj,
    IOptions<AlertasOptions> alertas,
    IOptions<AlmacenamientoOptions> opcionesAlmacenamiento) : IEquipamientoService
{
    private const string CarpetaEquipos = "equipos";
    private const string CarpetaFallas = "fallas";
    private const int LadoFoto = 1600;
    private static readonly CultureInfo Ar = CultureInfo.GetCultureInfo("es-AR");

    private static string ClaveFalla(int id) => $"Falla:{id}";

    // ---------- Inventario ----------

    /// <summary>
    /// El estado sale de la baja y de las fallas abiertas. En un lote (cantidad mayor a 1)
    /// una falla grave afecta a algunas unidades: el resto se sigue usando.
    /// </summary>
    private static EstadoEquipo EstadoDe(bool baja, int cantidad, int abiertas, int graves) =>
        baja ? EstadoEquipo.DadaDeBaja
        : graves > 0 && cantidad == 1 ? EstadoEquipo.FueraDeServicio
        : abiertas > 0 ? EstadoEquipo.ConFalla
        : EstadoEquipo.Operativa;

    public async Task<IReadOnlyList<EquipoDto>> ListarAsync(bool incluirBajas)
    {
        var query = db.Equipos.AsNoTracking();
        if (!incluirBajas) query = query.Where(e => e.FechaBaja == null);
        return await DtosAsync(query);
    }

    public async Task<EquipoDetalleDto> ObtenerAsync(int id)
    {
        var equipo = (await DtosAsync(db.Equipos.AsNoTracking().Where(e => e.Id == id))).FirstOrDefault()
            ?? throw new NoEncontradoException("El equipo no existe.");
        var fallas = await ProyectarFallas(db.FallasEquipo.AsNoTracking().Where(f => f.EquipoId == id)
            .OrderByDescending(f => f.FechaReporte)).ToListAsync();
        var tareas = await TareasDtoAsync(db.TareasMantenimiento.AsNoTracking().Where(t => t.EquipoId == id)
            .OrderByDescending(t => t.Activa).ThenBy(t => t.ProximaFecha));
        var mantenimientos = await db.MantenimientosRealizados.AsNoTracking().Where(m => m.EquipoId == id)
            .OrderByDescending(m => m.Fecha).ThenByDescending(m => m.Id)
            .Select(m => new MantenimientoDto(m.Id, m.TareaId, m.Tarea.Nombre, m.Fecha, m.Tecnico, m.Notas,
                m.Gasto == null ? m.Costo : m.Gasto.Estado == EstadoGasto.Registrado ? m.Gasto.Importe : null,
                m.Gasto != null && m.Gasto.Estado == EstadoGasto.Registrado,
                m.RegistradoPorId == null ? null
                    : db.Profesores.Where(p => p.UsuarioId == m.RegistradoPorId).Select(p => p.Nombre + " " + p.Apellido).FirstOrDefault()
                      ?? m.RegistradoPor!.Email))
            .ToListAsync();

        return new EquipoDetalleDto(equipo,
            fallas.Sum(f => f.Costo ?? 0) + mantenimientos.Sum(m => m.Costo ?? 0),
            equipo.Cantidad == 1 ? DiasParado(fallas, equipo.FechaBaja ?? reloj.Hoy) : 0,
            fallas, tareas, mantenimientos);
    }

    public async Task<EquipoDetalleDto> CrearAsync(CrearEquipoRequest request)
    {
        var equipo = new Equipo { FechaAlta = reloj.AhoraUtc };
        await AplicarAsync(equipo, request.Equipo, id: null);
        if (request.CargarEnGastos && (equipo.PrecioCompra is null or 0 || equipo.FechaCompra is null))
            throw new ReglaNegocioException("Para cargar la compra en Gastos indicá la fecha y el precio.");

        await using var tx = await db.Database.BeginTransactionAsync();
        if (request.CargarEnGastos)
            equipo.GastoCompraId = await CargarGastoAsync(CategoriaGasto.IdEquipamiento, equipo.FechaCompra!.Value,
                $"Compra: {equipo.Nombre}", equipo.PrecioCompra!.Value, request.MedioPago, proveedor: null);
        db.Equipos.Add(equipo);
        await db.SaveChangesAsync();
        historial.Registrar(nameof(Equipo), equipo.Id, "Alta", $"Equipo: {Describir(equipo)}.");
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return await ObtenerAsync(equipo.Id);
    }

    public async Task<EquipoDetalleDto> EditarAsync(int id, GuardarEquipoRequest request)
    {
        var equipo = await BuscarAsync(id);
        var antes = Describir(equipo);
        await AplicarAsync(equipo, request, id);
        var despues = Describir(equipo);
        if (antes != despues) historial.Registrar(nameof(Equipo), id, "Edicion", $"Equipo: {antes} → {despues}.");
        await db.SaveChangesAsync();
        return await ObtenerAsync(id);
    }

    public async Task<EquipoDetalleDto> DarDeBajaAsync(int id, string motivo)
    {
        if (string.IsNullOrWhiteSpace(motivo)) throw new ReglaNegocioException("Indicá el motivo de la baja.");
        var equipo = await BuscarAsync(id);
        if (equipo.FechaBaja is not null) throw new ReglaNegocioException("El equipo ya está dado de baja.");
        equipo.FechaBaja = reloj.Hoy;
        equipo.MotivoBaja = motivo.Trim();
        historial.Registrar(nameof(Equipo), id, "Baja", $"Equipo dado de baja: {equipo.Nombre}. Motivo: {equipo.MotivoBaja}");
        await db.SaveChangesAsync();
        return await ObtenerAsync(id);
    }

    public async Task<EquipoDetalleDto> ReactivarAsync(int id)
    {
        var equipo = await BuscarAsync(id);
        if (equipo.FechaBaja is null) throw new ReglaNegocioException("El equipo no está dado de baja.");
        equipo.FechaBaja = null;
        equipo.MotivoBaja = null;
        historial.Registrar(nameof(Equipo), id, "Reactivacion", $"Equipo reactivado: {equipo.Nombre}.");
        await db.SaveChangesAsync();
        return await ObtenerAsync(id);
    }

    public async Task SubirFotoAsync(int id, ArchivoEntrada archivo)
    {
        var equipo = await BuscarAsync(id);
        var anterior = equipo.Foto;
        equipo.Foto = await GuardarFotoAsync(CarpetaEquipos, id, archivo);
        await GuardarReemplazoAsync(equipo.Foto, anterior);
    }

    public async Task<ArchivoSalida> AbrirFotoAsync(int id) => Abrir((await BuscarAsync(id)).Foto);

    public async Task<ResumenEquipamientoDto> ResumenAsync()
    {
        var hoy = reloj.Hoy;
        var hasta = hoy.AddDays(alertas.Value.DiasAvisoMantenimiento);
        var equipos = await ListarAsync(incluirBajas: false);
        var fechas = await db.TareasMantenimiento.AsNoTracking()
            .Where(t => t.Activa && t.Equipo.FechaBaja == null && t.ProximaFecha <= hasta)
            .Select(t => t.ProximaFecha).ToListAsync();
        return new ResumenEquipamientoDto(
            equipos.Count(e => e.Estado == EstadoEquipo.FueraDeServicio),
            equipos.Count(e => e.Estado == EstadoEquipo.ConFalla),
            fechas.Count(f => f < hoy),
            fechas.Count(f => f >= hoy));
    }

    public async Task<IReadOnlyList<EquipoSalaDto>> SalaAsync()
    {
        var equipos = await db.Equipos.AsNoTracking().Where(e => e.FechaBaja == null)
            .OrderBy(e => e.Nombre).ThenBy(e => e.Id)
            .Select(e => new
            {
                e.Id, e.Nombre, e.Categoria, e.Marca, e.Modelo, e.Cantidad, TieneFoto = e.Foto != null,
                Fallas = e.Fallas.Where(f => f.Estado != EstadoFalla.Resuelta).OrderBy(f => f.FechaReporte)
                    .Select(f => new FallaSalaDto(f.Id, f.Descripcion, f.Gravedad, f.Estado, f.FechaReporte)).ToList()
            })
            .ToListAsync();
        return equipos.Select(e => new EquipoSalaDto(e.Id, e.Nombre, e.Categoria, e.Marca, e.Modelo, e.Cantidad,
            EstadoDe(false, e.Cantidad, e.Fallas.Count, e.Fallas.Count(f => f.Gravedad == GravedadFalla.Grave)), e.TieneFoto, e.Fallas)).ToList();
    }

    // ---------- Fallas ----------

    public async Task<IReadOnlyList<FallaDto>> FallasAsync(bool abiertas)
    {
        var query = db.FallasEquipo.AsNoTracking();
        var ordenadas = abiertas
            // Primero las que no dejan usar el equipo, y de esas las más viejas.
            ? query.Where(f => f.Estado != EstadoFalla.Resuelta && f.Equipo.FechaBaja == null)
                .OrderByDescending(f => f.Gravedad == GravedadFalla.Grave).ThenBy(f => f.FechaReporte)
            : query.Where(f => f.Estado == EstadoFalla.Resuelta)
                .OrderByDescending(f => f.FechaResolucion).ThenByDescending(f => f.Id);
        return await ProyectarFallas(ordenadas.Take(200)).ToListAsync();
    }

    public async Task<FallaReportadaDto> ReportarFallaAsync(int equipoId, ReportarFallaRequest request)
    {
        var equipo = await BuscarAsync(equipoId);
        if (equipo.FechaBaja is not null) throw new ReglaNegocioException("El equipo está dado de baja.");
        if (string.IsNullOrWhiteSpace(request.Descripcion)) throw new ReglaNegocioException("Contá qué le pasa.");

        var falla = new FallaEquipo
        {
            EquipoId = equipoId,
            Descripcion = request.Descripcion.Trim(),
            Gravedad = request.Gravedad!.Value,
            FechaReporte = reloj.AhoraUtc,
            ReportadoPorId = usuarioActual.IdRequerido
        };
        await using var tx = await db.Database.BeginTransactionAsync();
        db.FallasEquipo.Add(falla);
        await db.SaveChangesAsync();

        var grave = falla.Gravedad == GravedadFalla.Grave;
        historial.Registrar(nameof(FallaEquipo), falla.Id, "Alta",
            $"Falla en {equipo.Nombre} ({(grave ? "no se puede usar" : "se puede usar con cuidado")}): {falla.Descripcion}");
        // Al que la reporta no hace falta avisarle.
        var admins = (await notificaciones.AdministradoresAsync()).Where(a => a != falla.ReportadoPorId);
        await notificaciones.AgregarAsync(admins.Select(a => new NuevaNotificacion(a, TipoNotificacion.FallaReportada,
            grave ? $"{equipo.Nombre}: no se puede usar" : $"{equipo.Nombre}: falla reportada",
            falla.Descripcion, $"/admin/equipamiento/{equipoId}", ClaveFalla(falla.Id))).ToList());
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return new FallaReportadaDto(falla.Id);
    }

    public async Task SubirFotoFallaAsync(int fallaId, ArchivoEntrada archivo)
    {
        var falla = await BuscarFallaAsync(fallaId);
        if (!usuarioActual.EsRol(Roles.Administrador) && falla.ReportadoPorId != usuarioActual.IdRequerido)
            throw new SinPermisoException("Solo podés agregar fotos a las fallas que reportaste vos.");
        if (falla.Estado == EstadoFalla.Resuelta) throw new ReglaNegocioException("La falla ya está resuelta.");
        var anterior = falla.Foto;
        falla.Foto = await GuardarFotoAsync(CarpetaFallas, fallaId, archivo);
        await GuardarReemplazoAsync(falla.Foto, anterior);
    }

    public async Task<ArchivoSalida> AbrirFotoFallaAsync(int fallaId) => Abrir((await BuscarFallaAsync(fallaId)).Foto);

    public async Task<FallaDto> IniciarReparacionAsync(int fallaId, string? tecnico)
    {
        var falla = await BuscarFallaAsync(fallaId);
        if (falla.Estado != EstadoFalla.Reportada)
            throw new ReglaNegocioException(falla.Estado == EstadoFalla.Resuelta ? "La falla ya está resuelta." : "La falla ya está en reparación.");
        falla.Estado = EstadoFalla.EnReparacion;
        falla.FechaReparacion = reloj.Hoy;
        falla.Tecnico = Limpio(tecnico);
        historial.Registrar(nameof(FallaEquipo), fallaId, "CambioEstado",
            $"{falla.Equipo.Nombre}: en reparación{(falla.Tecnico is null ? "" : $" ({falla.Tecnico})")}. Falla: {falla.Descripcion}");
        await db.SaveChangesAsync();
        await notificaciones.ResolverAsync(ClaveFalla(fallaId));
        return await FallaAsync(fallaId);
    }

    public async Task<FallaDto> ResolverFallaAsync(int fallaId, ResolverFallaRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Trabajo)) throw new ReglaNegocioException("Contá qué se hizo.");
        await using var tx = await db.Database.BeginTransactionAsync();
        // Bloquea la falla: un doble clic no puede cargar el gasto dos veces.
        await db.Database.ExecuteSqlAsync($"SELECT 1 FROM \"FallasEquipo\" WHERE \"Id\" = {fallaId} FOR UPDATE");
        var falla = await BuscarFallaAsync(fallaId);
        if (falla.Estado == EstadoFalla.Resuelta) throw new ReglaNegocioException("La falla ya está resuelta.");

        var fecha = request.Fecha!.Value;
        if (fecha > reloj.Hoy) throw new ReglaNegocioException("La fecha no puede ser futura.");
        if (fecha < Dia(falla.FechaReporte)) throw new ReglaNegocioException("La fecha no puede ser anterior al reporte de la falla.");

        falla.Estado = EstadoFalla.Resuelta;
        falla.FechaResolucion = fecha;
        falla.Trabajo = request.Trabajo.Trim();
        falla.Tecnico = Limpio(request.Tecnico) ?? falla.Tecnico;
        falla.Costo = Costo(request.Costo);
        if (request.CargarEnGastos && falla.Costo is { } costo)
            falla.GastoId = await CargarGastoAsync(CategoriaGasto.IdMantenimiento, fecha,
                $"Reparación: {falla.Equipo.Nombre}", costo, request.MedioPago, falla.Tecnico);
        historial.Registrar(nameof(FallaEquipo), fallaId, "Resolucion",
            $"{falla.Equipo.Nombre}: falla resuelta. {falla.Trabajo}{TextoCosto(falla.Costo)}");
        await db.SaveChangesAsync();
        await notificaciones.ResolverAsync(ClaveFalla(fallaId));
        await tx.CommitAsync();
        return await FallaAsync(fallaId);
    }

    // ---------- Mantenimiento preventivo ----------

    public Task<IReadOnlyList<TareaMantenimientoDto>> TareasAsync() =>
        TareasDtoAsync(db.TareasMantenimiento.AsNoTracking().Where(t => t.Activa && t.Equipo.FechaBaja == null)
            .OrderBy(t => t.ProximaFecha).ThenBy(t => t.Equipo.Nombre));

    public async Task<TareaMantenimientoDto> CrearTareaAsync(int equipoId, GuardarTareaRequest request)
    {
        var equipo = await BuscarAsync(equipoId);
        if (equipo.FechaBaja is not null) throw new ReglaNegocioException("El equipo está dado de baja.");
        var tarea = new TareaMantenimiento { EquipoId = equipoId };
        await AplicarTareaAsync(tarea, request);
        db.TareasMantenimiento.Add(tarea);
        await db.SaveChangesAsync();
        historial.Registrar(nameof(TareaMantenimiento), tarea.Id, "Alta", $"{equipo.Nombre}: {DescribirTarea(tarea)}.");
        await db.SaveChangesAsync();
        return await TareaAsync(tarea.Id);
    }

    public async Task<TareaMantenimientoDto> EditarTareaAsync(int tareaId, GuardarTareaRequest request)
    {
        var tarea = await BuscarTareaAsync(tareaId);
        var antes = DescribirTarea(tarea);
        await AplicarTareaAsync(tarea, request);
        var despues = DescribirTarea(tarea);
        if (antes != despues) historial.Registrar(nameof(TareaMantenimiento), tareaId, "Edicion", $"{tarea.Equipo.Nombre}: {antes} → {despues}.");
        await db.SaveChangesAsync();
        return await TareaAsync(tareaId);
    }

    public async Task<TareaMantenimientoDto> RegistrarMantenimientoAsync(int tareaId, RegistrarMantenimientoRequest request)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlAsync($"SELECT 1 FROM \"TareasMantenimiento\" WHERE \"Id\" = {tareaId} FOR UPDATE");
        var tarea = await BuscarTareaAsync(tareaId);
        if (tarea.Equipo.FechaBaja is not null) throw new ReglaNegocioException("El equipo está dado de baja.");
        if (!tarea.Activa) throw new ReglaNegocioException("La tarea está desactivada.");

        var fecha = request.Fecha!.Value;
        if (fecha > reloj.Hoy) throw new ReglaNegocioException("La fecha no puede ser futura.");
        if (fecha < reloj.Hoy.AddYears(-5)) throw new ReglaNegocioException("La fecha es demasiado vieja.");
        if (await db.MantenimientosRealizados.AnyAsync(m => m.TareaId == tareaId && m.Fecha == fecha))
            throw new ReglaNegocioException($"\"{tarea.Nombre}\" ya está registrada el {fecha:dd/MM/yyyy}.");
        var ultima = await db.MantenimientosRealizados.Where(m => m.TareaId == tareaId).MaxAsync(m => (DateOnly?)m.Fecha);

        var hecho = new MantenimientoRealizado
        {
            EquipoId = tarea.EquipoId,
            TareaId = tareaId,
            Fecha = fecha,
            Tecnico = Limpio(request.Tecnico),
            Notas = Limpio(request.Notas),
            Costo = Costo(request.Costo),
            RegistradoPorId = usuarioActual.IdRequerido,
            FechaRegistro = reloj.AhoraUtc
        };
        if (request.CargarEnGastos && hecho.Costo is { } costo)
            hecho.GastoId = await CargarGastoAsync(CategoriaGasto.IdMantenimiento, fecha,
                $"{tarea.Nombre}: {tarea.Equipo.Nombre}", costo, request.MedioPago, hecho.Tecnico);
        db.MantenimientosRealizados.Add(hecho);

        // Cargar uno viejo no mueve la próxima fecha si ya hay otro más nuevo.
        if (ultima is null || fecha > ultima) tarea.ProximaFecha = fecha.AddDays(tarea.CadaDias);
        historial.Registrar(nameof(TareaMantenimiento), tareaId, "Realizado",
            $"{tarea.Equipo.Nombre}: {tarea.Nombre}, hecho el {fecha:dd/MM/yyyy}.{TextoCosto(hecho.Costo)} Próxima: {tarea.ProximaFecha:dd/MM/yyyy}.");
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return await TareaAsync(tareaId);
    }

    // ---------- Comunes ----------

    private async Task<List<EquipoDto>> DtosAsync(IQueryable<Equipo> query)
    {
        var filas = await query.OrderBy(e => e.Nombre).ThenBy(e => e.Id).Select(e => new
        {
            E = e,
            CompraEnGastos = e.GastoCompra != null && e.GastoCompra.Estado == EstadoGasto.Registrado,
            Abiertas = e.Fallas.Count(f => f.Estado != EstadoFalla.Resuelta),
            Graves = e.Fallas.Count(f => f.Estado != EstadoFalla.Resuelta && f.Gravedad == GravedadFalla.Grave),
            Ultimo = e.Mantenimientos.Max(m => (DateOnly?)m.Fecha),
            Proximo = e.Tareas.Where(t => t.Activa).Min(t => (DateOnly?)t.ProximaFecha)
        }).ToListAsync();

        return filas.Select(x => new EquipoDto(x.E.Id, x.E.Nombre, x.E.Categoria, x.E.Marca, x.E.Modelo, x.E.NumeroSerie, x.E.Cantidad,
            x.E.FechaCompra, x.E.PrecioCompra, x.E.GarantiaHasta, x.E.Notas, x.E.Foto != null, x.CompraEnGastos,
            EstadoDe(x.E.FechaBaja is not null, x.E.Cantidad, x.Abiertas, x.Graves), x.Abiertas,
            x.E.FechaBaja, x.E.MotivoBaja, x.Ultimo, x.E.FechaBaja is null ? x.Proximo : null)).ToList();
    }

    /// <summary>Si el costo está en Gastos manda el gasto: si se corrige o se anula allá, acá también.</summary>
    private IQueryable<FallaDto> ProyectarFallas(IQueryable<FallaEquipo> query) =>
        query.Select(f => new FallaDto(f.Id, f.EquipoId, f.Equipo.Nombre, f.Descripcion, f.Gravedad, f.Estado, f.Foto != null, f.FechaReporte,
            f.ReportadoPorId == null ? null
                : db.Profesores.Where(p => p.UsuarioId == f.ReportadoPorId).Select(p => p.Nombre + " " + p.Apellido).FirstOrDefault()
                  ?? f.ReportadoPor!.Email,
            f.FechaReparacion, f.Tecnico, f.FechaResolucion, f.Trabajo,
            f.Gasto == null ? f.Costo : f.Gasto.Estado == EstadoGasto.Registrado ? f.Gasto.Importe : null,
            f.Gasto != null && f.Gasto.Estado == EstadoGasto.Registrado));

    private async Task<FallaDto> FallaAsync(int id) =>
        await ProyectarFallas(db.FallasEquipo.AsNoTracking().Where(f => f.Id == id)).FirstAsync();

    private async Task<IReadOnlyList<TareaMantenimientoDto>> TareasDtoAsync(IQueryable<TareaMantenimiento> query)
    {
        var hoy = reloj.Hoy;
        var filas = await query.Select(t => new { T = t, Equipo = t.Equipo.Nombre, Ultima = t.Realizados.Max(m => (DateOnly?)m.Fecha) }).ToListAsync();
        return filas.Select(x => new TareaMantenimientoDto(x.T.Id, x.T.EquipoId, x.Equipo, x.T.Nombre, x.T.CadaDias, x.Ultima,
            x.T.ProximaFecha, x.T.ProximaFecha.DayNumber - hoy.DayNumber, x.T.Activa)).ToList();
    }

    private async Task<TareaMantenimientoDto> TareaAsync(int id) =>
        (await TareasDtoAsync(db.TareasMantenimiento.AsNoTracking().Where(t => t.Id == id))).First();

    private async Task<Equipo> BuscarAsync(int id) =>
        await db.Equipos.FirstOrDefaultAsync(e => e.Id == id) ?? throw new NoEncontradoException("El equipo no existe.");

    private async Task<FallaEquipo> BuscarFallaAsync(int id) =>
        await db.FallasEquipo.Include(f => f.Equipo).FirstOrDefaultAsync(f => f.Id == id) ?? throw new NoEncontradoException("La falla no existe.");

    private async Task<TareaMantenimiento> BuscarTareaAsync(int id) =>
        await db.TareasMantenimiento.Include(t => t.Equipo).FirstOrDefaultAsync(t => t.Id == id) ?? throw new NoEncontradoException("La tarea no existe.");

    private async Task AplicarAsync(Equipo equipo, GuardarEquipoRequest r, int? id)
    {
        var errores = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(r.Nombre)) errores["nombre"] = ["Poné un nombre."];
        if (r.FechaCompra > reloj.Hoy) errores["fechaCompra"] = ["La fecha de compra no puede ser futura."];
        if (r.GarantiaHasta is { } g && r.FechaCompra is { } c && g < c) errores["garantiaHasta"] = ["La garantía no puede terminar antes de la compra."];
        var serie = Limpio(r.NumeroSerie);
        if (serie is not null && await db.Equipos.AnyAsync(e => e.Id != id && e.NumeroSerie != null && e.NumeroSerie.ToLower() == serie.ToLower()))
            errores["numeroSerie"] = ["Ya hay un equipo con ese número de serie."];
        if (errores.Count > 0) throw new ReglaNegocioException(errores.Values.First()[0], errores);

        equipo.Nombre = r.Nombre.Trim();
        equipo.Categoria = r.Categoria!.Value;
        equipo.Marca = Limpio(r.Marca);
        equipo.Modelo = Limpio(r.Modelo);
        equipo.NumeroSerie = serie;
        equipo.Cantidad = r.Cantidad;
        equipo.FechaCompra = r.FechaCompra;
        equipo.PrecioCompra = r.PrecioCompra is { } p ? Math.Round(p, 2) : null;
        equipo.GarantiaHasta = r.GarantiaHasta;
        equipo.Notas = Limpio(r.Notas);
    }

    private async Task AplicarTareaAsync(TareaMantenimiento tarea, GuardarTareaRequest r)
    {
        var nombre = Limpio(r.Nombre) ?? throw new ReglaNegocioException("Poné un nombre a la tarea.");
        if (r.Activa && await db.TareasMantenimiento.AnyAsync(t => t.Id != tarea.Id && t.EquipoId == tarea.EquipoId && t.Activa && t.Nombre.ToLower() == nombre.ToLower()))
            throw new ReglaNegocioException($"El equipo ya tiene la tarea \"{nombre}\".");
        tarea.Nombre = nombre;
        tarea.CadaDias = r.CadaDias;
        tarea.ProximaFecha = r.Proxima!.Value;
        tarea.Activa = r.Activa;
    }

    private async Task<int> CargarGastoAsync(int categoriaId, DateOnly fecha, string descripcion, decimal importe, MedioPago? medio, string? proveedor)
    {
        if (medio is null) throw new ReglaNegocioException("Elegí el medio de pago para cargar el gasto.");
        if (descripcion.Length > 200) descripcion = descripcion[..200];
        return (await gastos.CrearAsync(new GuardarGastoRequest(fecha, categoriaId, descripcion, importe, medio, proveedor, EsFijo: false))).Id;
    }

    private async Task<string> GuardarFotoAsync(string carpeta, int id, ArchivoEntrada archivo)
    {
        var contenido = await Archivos.LeerAsync(archivo, opcionesAlmacenamiento.Value.MaximoMb);
        return await almacenamiento.GuardarAsync(carpeta, id, imagenes.AJpeg(contenido, LadoFoto).Contenido, "jpg");
    }

    private async Task GuardarReemplazoAsync(string nueva, string? anterior)
    {
        try
        {
            await db.SaveChangesAsync();
        }
        catch
        {
            almacenamiento.Borrar(nueva);
            throw;
        }
        if (anterior is not null) almacenamiento.Borrar(anterior);
    }

    private ArchivoSalida Abrir(string? clave) =>
        clave is not null && almacenamiento.Abrir(clave) is { } stream
            ? new ArchivoSalida(stream, Archivos.ContentTypeJpeg)
            : throw new NoEncontradoException("No hay foto.");

    private DateOnly Dia(DateTime utc) => DateOnly.FromDateTime(reloj.ALocal(utc));

    private int DiasParado(IEnumerable<FallaDto> fallas, DateOnly corte)
    {
        var total = 0;
        DateOnly? cubiertoHasta = null;
        foreach (var f in fallas.Where(f => f.Gravedad == GravedadFalla.Grave).OrderBy(f => f.FechaReporte))
        {
            var desde = Dia(f.FechaReporte);
            if (cubiertoHasta > desde) desde = cubiertoHasta.Value;
            var hasta = f.FechaResolucion ?? corte;
            if (hasta <= desde) continue;
            total += hasta.DayNumber - desde.DayNumber;
            cubiertoHasta = hasta;
        }
        return total;
    }

    private static decimal? Costo(decimal? costo) => costo is > 0 ? Math.Round(costo.Value, 2) : null;
    private static string TextoCosto(decimal? costo) => costo is null ? "" : $" Costo: {costo.Value.ToString("C", Ar)}.";
    private static string? Limpio(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private static string DescribirTarea(TareaMantenimiento t) =>
        $"{t.Nombre}, cada {t.CadaDias} días, próxima {t.ProximaFecha:dd/MM/yyyy}{(t.Activa ? "" : ", desactivada")}";

    private static string Describir(Equipo e) =>
        string.Join(", ", new[]
        {
            e.Nombre,
            e.Categoria == CategoriaEquipo.PesoLibre ? "Peso libre" : e.Categoria.ToString(),
            e.Marca,
            e.Modelo,
            e.NumeroSerie is null ? null : $"serie {e.NumeroSerie}",
            e.Cantidad > 1 ? $"{e.Cantidad} unidades" : null,
            e.FechaCompra is { } c ? $"comprado el {c:dd/MM/yyyy}" : null,
            e.PrecioCompra?.ToString("C", Ar),
            e.GarantiaHasta is { } g ? $"garantía hasta {g:dd/MM/yyyy}" : null
        }.Where(x => x is not null));
}
