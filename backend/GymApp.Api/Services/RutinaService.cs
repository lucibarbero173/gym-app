using GymApp.Api.Data;
using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services.Common;
using Microsoft.EntityFrameworkCore;

namespace GymApp.Api.Services;

public interface IRutinaService
{
    Task<IReadOnlyList<RutinaListadoDto>> ListarAsync(int? socioId, int? profesorId, EstadoRutina? estado, bool soloMias);
    Task<RutinaDto> ObtenerAsync(int id);
    Task<RutinaDto> CrearAsync(GuardarRutinaRequest request);
    Task<RutinaDto> EditarAsync(int id, GuardarRutinaRequest request);
    /// <summary>Cambia solo el peso indicado de un ejercicio, sin editar el resto de la rutina.</summary>
    Task<RutinaEjercicioDto> ActualizarPesoAsync(int rutinaEjercicioId, decimal peso);
    Task<RutinaDto> ActivarAsync(int id);
    Task<RutinaDto> FinalizarAsync(int id);
    Task<RutinaDto> DuplicarAsync(int id, int socioId);
    Task<RutinaDto> ReasignarAsync(int id, int profesorId);
    Task<IReadOnlyList<ProgresoEjercicioDto>> ProgresoAsync(int id);
}

/// <summary>
/// Rutinas. Los profesores ven todas, pero solo editan las suyas; el administrador puede todo y además reasignarlas.
/// </summary>
public class RutinaService(
    AppDbContext db,
    IProfesorService profesores,
    IEntrenamientoService entrenamiento,
    IHistorialService historial,
    IUsuarioActual usuarioActual,
    IReloj reloj) : IRutinaService
{
    private bool EsAdmin => usuarioActual.EsRol(Roles.Administrador);

    public async Task<IReadOnlyList<RutinaListadoDto>> ListarAsync(int? socioId, int? profesorId, EstadoRutina? estado, bool soloMias)
    {
        var query = db.Rutinas.AsNoTracking();
        if (soloMias && !EsAdmin) profesorId = await profesores.IdActualAsync();
        if (socioId is not null) query = query.Where(r => r.SocioId == socioId);
        if (profesorId is not null) query = query.Where(r => r.ProfesorId == profesorId);
        if (estado is not null) query = query.Where(r => r.Estado == estado);

        return await query
            .OrderBy(r => r.Estado == EstadoRutina.Activa ? 0 : r.Estado == EstadoRutina.Borrador ? 1 : 2)
            .ThenByDescending(r => r.FechaModificacion)
            .Take(300)
            .Select(Listado)
            .ToListAsync();
    }

    public async Task<RutinaDto> ObtenerAsync(int id)
    {
        var rutina = await ConDetalle().AsNoTracking().FirstOrDefaultAsync(r => r.Id == id)
            ?? throw new NoEncontradoException("La rutina no existe.");
        return ADto(rutina, await PuedeEditarAsync(rutina));
    }

    public async Task<RutinaDto> CrearAsync(GuardarRutinaRequest request)
    {
        var profesorId = await ProfesorDeLaNuevaAsync(request.ProfesorId);
        var socio = await db.Socios.AsNoTracking().FirstOrDefaultAsync(s => s.Id == request.SocioId)
            ?? throw new NoEncontradoException("El socio no existe.");
        if (socio.Estado != EstadoSocio.Activo)
            throw new ReglaNegocioException($"{socio.Nombre} {socio.Apellido} no está activo: no se le puede armar una rutina.");
        ValidarFechas(request);

        var ahora = reloj.AhoraUtc;
        var rutina = new Rutina
        {
            SocioId = socio.Id,
            ProfesorId = profesorId,
            Estado = EstadoRutina.Borrador,
            FechaCreacion = ahora,
        };
        await AplicarAsync(rutina, request);
        db.Rutinas.Add(rutina);
        await db.SaveChangesAsync();

        historial.Registrar(nameof(Rutina), rutina.Id, "Alta", $"Rutina \"{rutina.Nombre}\" creada como borrador.", socio.Id);
        await db.SaveChangesAsync();
        return await ObtenerAsync(rutina.Id);
    }

    public async Task<RutinaDto> EditarAsync(int id, GuardarRutinaRequest request)
    {
        var rutina = await ConDetalle().FirstOrDefaultAsync(r => r.Id == id)
            ?? throw new NoEncontradoException("La rutina no existe.");
        await AsegurarPuedeEditarAsync(rutina);
        if (rutina.Estado == EstadoRutina.Finalizada)
            throw new ReglaNegocioException("La rutina está finalizada. Duplicala para armar una nueva a partir de esta.");
        if (request.SocioId != rutina.SocioId)
            throw new ReglaNegocioException("No se puede cambiar el socio de una rutina. Duplicala para otro socio.");
        ValidarFechas(request);

        await AplicarAsync(rutina, request);
        if (rutina.Estado == EstadoRutina.Activa) ValidarCompleta(rutina);
        await db.SaveChangesAsync();
        return await ObtenerAsync(id);
    }

    public async Task<RutinaEjercicioDto> ActualizarPesoAsync(int rutinaEjercicioId, decimal peso)
    {
        var ejercicio = await db.RutinaEjercicios.Include(e => e.Ejercicio).Include(e => e.RutinaDia).ThenInclude(d => d.Rutina)
            .FirstOrDefaultAsync(e => e.Id == rutinaEjercicioId)
            ?? throw new NoEncontradoException("Ese ejercicio ya no está en la rutina. Actualizá la página.");
        var rutina = ejercicio.RutinaDia.Rutina;
        await AsegurarPuedeEditarAsync(rutina);
        if (rutina.Estado == EstadoRutina.Finalizada)
            throw new ReglaNegocioException("La rutina está finalizada. Duplicala para armar una nueva a partir de esta.");

        var antes = ejercicio.PesoSugerido;
        if (antes == peso) return AEjercicioDto(ejercicio);

        CambiarPeso(rutina, ejercicio, peso);
        rutina.FechaModificacion = reloj.AhoraUtc;
        historial.Registrar(nameof(Rutina), rutina.Id, "CambioPeso",
            $"Rutina \"{rutina.Nombre}\", {ejercicio.Ejercicio.Nombre}: peso indicado {(antes is null ? "sin definir" : $"{antes:0.##} kg")} → {peso:0.##} kg.",
            rutina.SocioId);
        await db.SaveChangesAsync();
        return AEjercicioDto(ejercicio);
    }

    /// <summary>Con la rutina activa se guarda cuándo cambió, para que el socio arranque con el peso nuevo.</summary>
    private void CambiarPeso(Rutina rutina, RutinaEjercicio ejercicio, decimal? peso)
    {
        if (ejercicio.PesoSugerido == peso) return;
        ejercicio.PesoSugerido = peso;
        if (rutina.Estado == EstadoRutina.Activa) ejercicio.FechaPesoSugerido = reloj.AhoraUtc;
    }

    public async Task<RutinaDto> ActivarAsync(int id)
    {
        var rutina = await ConDetalle().FirstOrDefaultAsync(r => r.Id == id)
            ?? throw new NoEncontradoException("La rutina no existe.");
        await AsegurarPuedeEditarAsync(rutina);
        if (rutina.Estado == EstadoRutina.Activa) return await ObtenerAsync(id);
        if (rutina.Estado == EstadoRutina.Finalizada)
            throw new ReglaNegocioException("La rutina está finalizada. Duplicala para volver a usarla.");
        ValidarCompleta(rutina);

        await using var transaccion = await db.Database.BeginTransactionAsync();

        // Una sola activa por socio: la anterior se finaliza (aunque sea de otro profesor).
        var anteriores = await db.Rutinas.Where(r => r.SocioId == rutina.SocioId && r.Estado == EstadoRutina.Activa).ToListAsync();
        foreach (var anterior in anteriores)
        {
            anterior.Estado = EstadoRutina.Finalizada;
            anterior.FechaFin ??= reloj.Hoy;
            anterior.FechaModificacion = reloj.AhoraUtc;
            historial.Registrar(nameof(Rutina), anterior.Id, "Finalizacion",
                $"Rutina \"{anterior.Nombre}\" finalizada al activar \"{rutina.Nombre}\".", rutina.SocioId);
        }
        await db.SaveChangesAsync();

        rutina.Estado = EstadoRutina.Activa;
        rutina.FechaModificacion = reloj.AhoraUtc;
        historial.Registrar(nameof(Rutina), rutina.Id, "Activacion", $"Rutina \"{rutina.Nombre}\" activada: el socio ya la puede ver.", rutina.SocioId);
        await db.SaveChangesAsync();
        await transaccion.CommitAsync();
        return await ObtenerAsync(id);
    }

    public async Task<RutinaDto> FinalizarAsync(int id)
    {
        var rutina = await db.Rutinas.FirstOrDefaultAsync(r => r.Id == id)
            ?? throw new NoEncontradoException("La rutina no existe.");
        await AsegurarPuedeEditarAsync(rutina);
        if (rutina.Estado == EstadoRutina.Finalizada) return await ObtenerAsync(id);

        var antes = rutina.Estado;
        rutina.Estado = EstadoRutina.Finalizada;
        if (antes == EstadoRutina.Activa) rutina.FechaFin ??= reloj.Hoy;
        rutina.FechaModificacion = reloj.AhoraUtc;
        historial.Registrar(nameof(Rutina), id, antes == EstadoRutina.Borrador ? "Descarte" : "Finalizacion",
            $"Rutina \"{rutina.Nombre}\": {antes} → Finalizada.", rutina.SocioId);
        await db.SaveChangesAsync();
        return await ObtenerAsync(id);
    }

    public async Task<RutinaDto> DuplicarAsync(int id, int socioId)
    {
        var original = await ConDetalle().AsNoTracking().FirstOrDefaultAsync(r => r.Id == id)
            ?? throw new NoEncontradoException("La rutina no existe.");

        var request = new GuardarRutinaRequest(
            socioId,
            socioId == original.SocioId ? $"{original.Nombre} (copia)" : original.Nombre,
            original.Objetivo,
            reloj.Hoy,
            null,
            original.Observaciones,
            original.Dias.OrderBy(d => d.Orden).Select(d => new GuardarRutinaDia(
                null, d.Nombre, DiasSemana.DeMascara(d.DiasSemana),
                d.Ejercicios.OrderBy(e => e.Orden).Select(e => new GuardarRutinaEjercicio(
                    null, e.EjercicioId, e.Series, e.RepeticionesMin, e.RepeticionesMax, e.Segundos,
                    e.PesoSugerido, e.DescansoSegundos, e.Nota)).ToList())).ToList(),
            // El admin conserva el profesor de la original; el profesor la duplica a su nombre.
            EsAdmin ? original.ProfesorId : null);

        return await CrearAsync(request);
    }

    public async Task<RutinaDto> ReasignarAsync(int id, int profesorId)
    {
        if (!EsAdmin) throw new SinPermisoException("Solo el administrador puede reasignar rutinas.");
        var rutina = await db.Rutinas.Include(r => r.Profesor).FirstOrDefaultAsync(r => r.Id == id)
            ?? throw new NoEncontradoException("La rutina no existe.");
        var nuevo = await db.Profesores.FirstOrDefaultAsync(p => p.Id == profesorId)
            ?? throw new NoEncontradoException("El profesor no existe.");
        if (!nuevo.Activo) throw new ReglaNegocioException("El profesor está dado de baja.");
        if (rutina.ProfesorId == profesorId) return await ObtenerAsync(id);

        historial.Registrar(nameof(Rutina), id, "Reasignacion",
            $"Rutina \"{rutina.Nombre}\": profesor {rutina.Profesor.Nombre} {rutina.Profesor.Apellido} → {nuevo.Nombre} {nuevo.Apellido}.", rutina.SocioId);
        rutina.ProfesorId = profesorId;
        rutina.FechaModificacion = reloj.AhoraUtc;
        await db.SaveChangesAsync();
        return await ObtenerAsync(id);
    }

    public async Task<IReadOnlyList<ProgresoEjercicioDto>> ProgresoAsync(int id)
    {
        var rutina = await ConDetalle().AsNoTracking().FirstOrDefaultAsync(r => r.Id == id)
            ?? throw new NoEncontradoException("La rutina no existe.");
        var ejercicios = rutina.Dias.OrderBy(d => d.Orden)
            .SelectMany(d => d.Ejercicios.OrderBy(e => e.Orden))
            .Select(e => e.EjercicioId).Distinct().ToList();
        return await entrenamiento.ProgresoAsync(rutina.SocioId, ejercicios);
    }

    // ---------- helpers ----------

    private IQueryable<Rutina> ConDetalle() => db.Rutinas
        .Include(r => r.Socio)
        .Include(r => r.Profesor)
        .Include(r => r.Dias).ThenInclude(d => d.Ejercicios).ThenInclude(e => e.Ejercicio)
        .AsSplitQuery();

    private static readonly System.Linq.Expressions.Expression<Func<Rutina, RutinaListadoDto>> Listado = r => new RutinaListadoDto(
        r.Id, r.Nombre, r.SocioId, r.Socio.Nombre + " " + r.Socio.Apellido, r.ProfesorId, r.Profesor.Nombre + " " + r.Profesor.Apellido,
        r.Objetivo, r.Estado, r.FechaInicio, r.FechaFin, r.Dias.Count, r.FechaModificacion);

    private async Task<int> ProfesorDeLaNuevaAsync(int? pedido)
    {
        if (!EsAdmin) return await profesores.IdActualAsync();
        if (pedido is null) throw new ReglaNegocioException("Elegí el profesor de la rutina.");
        var profesor = await db.Profesores.AsNoTracking().FirstOrDefaultAsync(p => p.Id == pedido)
            ?? throw new NoEncontradoException("El profesor no existe.");
        if (!profesor.Activo) throw new ReglaNegocioException("El profesor está dado de baja.");
        return profesor.Id;
    }

    private async Task<bool> PuedeEditarAsync(Rutina rutina)
    {
        if (EsAdmin) return true;
        if (!usuarioActual.EsRol(Roles.Profesor)) return false;
        try { return rutina.ProfesorId == await profesores.IdActualAsync(); }
        catch (SinPermisoException) { return false; }
    }

    private async Task AsegurarPuedeEditarAsync(Rutina rutina)
    {
        if (!await PuedeEditarAsync(rutina))
            throw new SinPermisoException("Solo el profesor que armó la rutina puede modificarla. Podés duplicarla para armar una tuya.");
    }

    private static void ValidarFechas(GuardarRutinaRequest r)
    {
        if (r.FechaFin is not null && r.FechaFin < r.FechaInicio)
            throw new ReglaNegocioException("La fecha de fin no puede ser anterior a la de inicio.");
    }

    private static void ValidarCompleta(Rutina rutina)
    {
        if (rutina.Dias.Count == 0)
            throw new ReglaNegocioException("La rutina no tiene días. Agregá al menos uno con ejercicios.");
        var vacio = rutina.Dias.FirstOrDefault(d => d.Ejercicios.Count == 0);
        if (vacio is not null)
            throw new ReglaNegocioException($"El día \"{vacio.Nombre}\" no tiene ejercicios.");
    }

    /// <summary>
    /// Copia los datos del pedido a la rutina. Los días y ejercicios que vienen con Id se actualizan
    /// (así el historial de pesos del socio sigue apuntando a ellos); los que faltan se borran.
    /// </summary>
    private async Task AplicarAsync(Rutina rutina, GuardarRutinaRequest r)
    {
        if (r.Dias.Count > 7) throw new ReglaNegocioException("Una rutina puede tener hasta 7 días.");
        if (r.Dias.Any(d => d.Ejercicios.Count > 25)) throw new ReglaNegocioException("Un día puede tener hasta 25 ejercicios.");

        rutina.Nombre = r.Nombre.Trim();
        rutina.Objetivo = r.Objetivo!.Value;
        rutina.FechaInicio = r.FechaInicio!.Value;
        rutina.FechaFin = r.FechaFin;
        rutina.Observaciones = string.IsNullOrWhiteSpace(r.Observaciones) ? null : r.Observaciones.Trim();
        rutina.FechaModificacion = reloj.AhoraUtc;

        // Ejercicios de la biblioteca: los nuevos tienen que estar activos; los que ya estaban en la rutina se pueden conservar.
        var yaUsados = rutina.Dias.SelectMany(d => d.Ejercicios).Select(e => e.EjercicioId).ToHashSet();
        var pedidos = r.Dias.SelectMany(d => d.Ejercicios).Select(e => e.EjercicioId!.Value).Distinct().ToList();
        var biblioteca = await db.Ejercicios.Where(e => pedidos.Contains(e.Id)).ToDictionaryAsync(e => e.Id);
        foreach (var ejercicioId in pedidos)
        {
            if (!biblioteca.TryGetValue(ejercicioId, out var ej)) throw new NoEncontradoException("Uno de los ejercicios no existe.");
            if (!ej.Activo && !yaUsados.Contains(ejercicioId))
                throw new ReglaNegocioException($"El ejercicio \"{ej.Nombre}\" está dado de baja en la biblioteca.");
        }

        var diasExistentes = rutina.Dias.ToDictionary(d => d.Id);
        var ejerciciosExistentes = rutina.Dias.SelectMany(d => d.Ejercicios).ToDictionary(e => e.Id);
        var diasQueQuedan = new List<RutinaDia>();

        for (var i = 0; i < r.Dias.Count; i++)
        {
            var pd = r.Dias[i];
            RutinaDia dia;
            if (pd.Id is { } diaId)
            {
                if (!diasExistentes.TryGetValue(diaId, out dia!)) throw new ReglaNegocioException("Uno de los días no pertenece a esta rutina.");
            }
            else
            {
                dia = new RutinaDia();
            }
            dia.Orden = i + 1;
            dia.Nombre = pd.Nombre.Trim();
            dia.DiasSemana = DiasSemana.AMascara(pd.DiasSemana ?? []);

            var ejerciciosDelDia = new List<RutinaEjercicio>();
            for (var j = 0; j < pd.Ejercicios.Count; j++)
            {
                var pe = pd.Ejercicios[j];
                ValidarPrescripcion(pe, biblioteca[pe.EjercicioId!.Value].Nombre);
                RutinaEjercicio ej;
                if (pe.Id is { } ejId)
                {
                    if (!ejerciciosExistentes.Remove(ejId, out ej!)) throw new ReglaNegocioException("Uno de los ejercicios no pertenece a esta rutina.");
                }
                else
                {
                    ej = new RutinaEjercicio();
                }
                ej.EjercicioId = pe.EjercicioId!.Value;
                ej.Orden = j + 1;
                ej.Series = pe.Series;
                ej.RepeticionesMin = pe.Segundos is null ? pe.RepeticionesMin : null;
                ej.RepeticionesMax = pe.Segundos is null && pe.RepeticionesMax != pe.RepeticionesMin ? pe.RepeticionesMax : null;
                ej.Segundos = pe.Segundos;
                if (pe.Id is null) ej.PesoSugerido = pe.PesoSugerido;
                else CambiarPeso(rutina, ej, pe.PesoSugerido);
                ej.DescansoSegundos = pe.DescansoSegundos;
                ej.Nota = string.IsNullOrWhiteSpace(pe.Nota) ? null : pe.Nota.Trim();
                ejerciciosDelDia.Add(ej);
            }
            dia.Ejercicios.Clear();
            dia.Ejercicios.AddRange(ejerciciosDelDia);
            diasQueQuedan.Add(dia);
        }

        // Lo que no vino en el pedido se borra (el historial de sesiones queda, con la referencia en null).
        db.RutinaEjercicios.RemoveRange(ejerciciosExistentes.Values);
        db.RutinaDias.RemoveRange(rutina.Dias.Where(d => !diasQueQuedan.Contains(d)));
        rutina.Dias.Clear();
        rutina.Dias.AddRange(diasQueQuedan);
    }

    private static void ValidarPrescripcion(GuardarRutinaEjercicio e, string nombre)
    {
        if (e.Segundos is null && e.RepeticionesMin is null)
            throw new ReglaNegocioException($"{nombre}: indicá las repeticiones o la duración.");
        if (e.Segundos is null && e.RepeticionesMax is not null && e.RepeticionesMax < e.RepeticionesMin)
            throw new ReglaNegocioException($"{nombre}: el máximo de repeticiones no puede ser menor que el mínimo.");
    }

    private static RutinaDto ADto(Rutina r, bool puedeEditar) => new(
        r.Id, r.Nombre, r.SocioId, $"{r.Socio.Nombre} {r.Socio.Apellido}", r.ProfesorId, $"{r.Profesor.Nombre} {r.Profesor.Apellido}",
        r.Objetivo, r.Estado, r.FechaInicio, r.FechaFin, r.Observaciones, r.FechaModificacion, puedeEditar,
        r.Dias.OrderBy(d => d.Orden).Select(ADiaDto).ToList());

    internal static RutinaDiaDto ADiaDto(RutinaDia d) => new(
        d.Id, d.Orden, d.Nombre, DiasSemana.DeMascara(d.DiasSemana),
        d.Ejercicios.OrderBy(e => e.Orden).Select(AEjercicioDto).ToList());

    internal static RutinaEjercicioDto AEjercicioDto(RutinaEjercicio e) => new(
        e.Id, e.EjercicioId, e.Ejercicio.Nombre, e.Ejercicio.GrupoMuscular, e.Ejercicio.VideoUrl, e.Orden, e.Series,
        e.RepeticionesMin, e.RepeticionesMax, e.Segundos, e.PesoSugerido, e.DescansoSegundos, e.Nota);
}
