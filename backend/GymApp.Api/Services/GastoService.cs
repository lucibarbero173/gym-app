using System.Globalization;
using GymApp.Api.Data;
using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GymApp.Api.Services;

public interface IGastoService
{
    Task<ListadoGastosDto> ListarAsync(DateOnly desde, DateOnly hasta, int? categoriaId, string? texto, bool incluirAnulados);
    Task<GastoDto> ObtenerAsync(int id);
    Task<GastoDto> CrearAsync(GuardarGastoRequest request);
    Task<GastoDto> EditarAsync(int id, GuardarGastoRequest request);
    Task<GastoDto> AnularAsync(int id, string motivo);

    Task<GastoDto> SubirComprobanteAsync(int id, ArchivoEntrada archivo);
    Task<ArchivoSalida> AbrirComprobanteAsync(int id);

    /// <summary>Gastos fijos del mes anterior que todavía no se cargaron en el mes pedido.</summary>
    Task<IReadOnlyList<GastoFijoPropuestoDto>> FijosPendientesAsync(int anio, int mes);
    Task<IReadOnlyList<GastoDto>> CargarFijosAsync(int anio, int mes, CargarGastosFijosRequest request);

    Task<IReadOnlyList<CategoriaGastoDto>> CategoriasAsync();
    Task<CategoriaGastoDto> CrearCategoriaAsync(GuardarCategoriaGastoRequest request);
    Task<CategoriaGastoDto> EditarCategoriaAsync(int id, GuardarCategoriaGastoRequest request);
}

public class GastoService(
    AppDbContext db,
    IHistorialService historial,
    IUsuarioActual usuarioActual,
    IAlmacenamientoArchivos almacenamiento,
    IProcesadorImagenes imagenes,
    IReloj reloj,
    IOptions<AlmacenamientoOptions> opcionesAlmacenamiento) : IGastoService
{
    private const string Carpeta = "gastos";
    private const int LadoImagen = 2400;
    private static readonly CultureInfo Ar = CultureInfo.GetCultureInfo("es-AR");

    // ---------- Gastos ----------

    public async Task<ListadoGastosDto> ListarAsync(DateOnly desde, DateOnly hasta, int? categoriaId, string? texto, bool incluirAnulados)
    {
        if (desde > hasta) throw new ReglaNegocioException("La fecha 'desde' no puede ser posterior a 'hasta'.");
        if (hasta.DayNumber - desde.DayNumber > 800) throw new ReglaNegocioException("Elegí un período de hasta 2 años.");

        var query = db.Gastos.AsNoTracking().Where(g => g.Fecha >= desde && g.Fecha <= hasta);
        if (categoriaId is { } c) query = query.Where(g => g.CategoriaId == c);
        if (!string.IsNullOrWhiteSpace(texto))
        {
            var patron = $"%{texto.Trim()}%";
            query = query.Where(g => EF.Functions.ILike(EF.Functions.Unaccent(g.Descripcion), EF.Functions.Unaccent(patron))
                || (g.Proveedor != null && EF.Functions.ILike(EF.Functions.Unaccent(g.Proveedor), EF.Functions.Unaccent(patron))));
        }

        var registrados = query.Where(g => g.Estado == EstadoGasto.Registrado);
        var porCategoria = await registrados
            .GroupBy(g => new { g.CategoriaId, g.Categoria.Nombre })
            .Select(x => new TotalCategoriaDto(x.Key.CategoriaId, x.Key.Nombre, x.Sum(g => g.Importe)))
            .ToListAsync();

        if (!incluirAnulados) query = registrados;
        var items = await Proyectar(query.OrderByDescending(g => g.Fecha).ThenByDescending(g => g.Id)).ToListAsync();

        return new ListadoGastosDto(items, porCategoria.Sum(x => x.Total), porCategoria.OrderByDescending(x => x.Total).ToList());
    }

    public async Task<GastoDto> ObtenerAsync(int id) =>
        await Proyectar(db.Gastos.AsNoTracking().Where(g => g.Id == id)).FirstOrDefaultAsync()
        ?? throw new NoEncontradoException("El gasto no existe.");

    public async Task<GastoDto> CrearAsync(GuardarGastoRequest request)
    {
        var categoria = await ValidarAsync(request, categoriaActual: null);
        var gasto = new Gasto
        {
            Fecha = request.Fecha!.Value,
            CategoriaId = categoria.Id,
            Descripcion = request.Descripcion.Trim(),
            Importe = Math.Round(request.Importe, 2),
            MedioPago = request.MedioPago!.Value,
            Proveedor = Limpio(request.Proveedor),
            EsFijo = request.EsFijo,
            RegistradoPorId = usuarioActual.IdRequerido,
            FechaRegistro = reloj.AhoraUtc
        };
        db.Gastos.Add(gasto);
        await db.SaveChangesAsync();

        historial.Registrar(nameof(Gasto), gasto.Id, "Alta", $"Gasto: {Describir(gasto, categoria.Nombre)}.");
        await db.SaveChangesAsync();
        return await ObtenerAsync(gasto.Id);
    }

    public async Task<GastoDto> EditarAsync(int id, GuardarGastoRequest request)
    {
        var gasto = await db.Gastos.Include(g => g.Categoria).FirstOrDefaultAsync(g => g.Id == id)
            ?? throw new NoEncontradoException("El gasto no existe.");
        if (gasto.Estado == EstadoGasto.Anulado) throw new ReglaNegocioException("El gasto está anulado: no se puede editar.");
        var categoria = await ValidarAsync(request, gasto.CategoriaId);

        var antes = Describir(gasto, gasto.Categoria.Nombre);
        gasto.Fecha = request.Fecha!.Value;
        gasto.CategoriaId = categoria.Id;
        gasto.Categoria = categoria;
        gasto.Descripcion = request.Descripcion.Trim();
        gasto.Importe = Math.Round(request.Importe, 2);
        gasto.MedioPago = request.MedioPago!.Value;
        gasto.Proveedor = Limpio(request.Proveedor);
        gasto.EsFijo = request.EsFijo;
        var despues = Describir(gasto, categoria.Nombre);

        if (antes != despues) historial.Registrar(nameof(Gasto), gasto.Id, "Edicion", $"Gasto: {antes} → {despues}.");
        await db.SaveChangesAsync();
        return await ObtenerAsync(id);
    }

    public async Task<GastoDto> AnularAsync(int id, string motivo)
    {
        if (string.IsNullOrWhiteSpace(motivo)) throw new ReglaNegocioException("Indicá el motivo de la anulación.");
        var gasto = await db.Gastos.Include(g => g.Categoria).FirstOrDefaultAsync(g => g.Id == id)
            ?? throw new NoEncontradoException("El gasto no existe.");
        if (gasto.Estado == EstadoGasto.Anulado) throw new ReglaNegocioException("El gasto ya está anulado.");

        gasto.Estado = EstadoGasto.Anulado;
        gasto.MotivoAnulacion = motivo.Trim();
        historial.Registrar(nameof(Gasto), gasto.Id, "Anulacion", $"Gasto anulado: {Describir(gasto, gasto.Categoria.Nombre)}. Motivo: {gasto.MotivoAnulacion}");
        await db.SaveChangesAsync();
        return await ObtenerAsync(id);
    }

    // ---------- Comprobante ----------

    public async Task<GastoDto> SubirComprobanteAsync(int id, ArchivoEntrada archivo)
    {
        var gasto = await db.Gastos.FirstOrDefaultAsync(g => g.Id == id)
            ?? throw new NoEncontradoException("El gasto no existe.");
        if (gasto.Estado == EstadoGasto.Anulado) throw new ReglaNegocioException("El gasto está anulado.");

        var contenido = await Archivos.LeerAsync(archivo, opcionesAlmacenamiento.Value.MaximoMb);
        string clave, tipo;
        if (Archivos.EsPdf(contenido))
            (clave, tipo) = (await almacenamiento.GuardarAsync(Carpeta, gasto.Fecha.Year, contenido, "pdf"), Archivos.ContentTypePdf);
        else if (imagenes.EsImagen(contenido))
            (clave, tipo) = (await almacenamiento.GuardarAsync(Carpeta, gasto.Fecha.Year, imagenes.AJpeg(contenido, LadoImagen, 85).Contenido, "jpg"), Archivos.ContentTypeJpeg);
        else
            throw new ReglaNegocioException("Subí el comprobante en PDF o como foto (JPG, PNG o WebP).");

        var anterior = gasto.Comprobante;
        gasto.Comprobante = clave;
        gasto.ComprobanteContentType = tipo;
        historial.Registrar(nameof(Gasto), gasto.Id, "Comprobante", anterior is null ? "Se adjuntó el comprobante." : "Se reemplazó el comprobante.");
        try
        {
            await db.SaveChangesAsync();
        }
        catch
        {
            almacenamiento.Borrar(clave);
            throw;
        }
        if (anterior is not null) almacenamiento.Borrar(anterior);
        return await ObtenerAsync(id);
    }

    public async Task<ArchivoSalida> AbrirComprobanteAsync(int id)
    {
        var gasto = await db.Gastos.AsNoTracking().FirstOrDefaultAsync(g => g.Id == id)
            ?? throw new NoEncontradoException("El gasto no existe.");
        if (gasto.Comprobante is null) throw new NoEncontradoException("El gasto no tiene comprobante.");
        var stream = almacenamiento.Abrir(gasto.Comprobante) ?? throw new NoEncontradoException("No se encontró el archivo del comprobante.");
        return new ArchivoSalida(stream, gasto.ComprobanteContentType ?? "application/octet-stream");
    }

    // ---------- Gastos fijos ----------

    public async Task<IReadOnlyList<GastoFijoPropuestoDto>> FijosPendientesAsync(int anio, int mes)
    {
        var (inicio, fin) = Mes(anio, mes);
        var anteriorInicio = inicio.AddMonths(-1);

        var delMesAnterior = await db.Gastos.AsNoTracking()
            .Where(g => g.EsFijo && g.Estado == EstadoGasto.Registrado && g.Fecha >= anteriorInicio && g.Fecha < inicio && g.Categoria.Activa)
            .OrderBy(g => g.Fecha).ThenBy(g => g.Id)
            .Select(g => new { g.Id, g.CategoriaId, Categoria = g.Categoria.Nombre, g.Descripcion, g.Importe, g.Fecha, g.MedioPago, g.Proveedor })
            .ToListAsync();
        if (delMesAnterior.Count == 0) return [];

        // Ya cargados este mes: misma categoría y descripción (sin importar mayúsculas).
        var cargados = (await db.Gastos.AsNoTracking()
                .Where(g => g.Estado == EstadoGasto.Registrado && g.Fecha >= inicio && g.Fecha <= fin)
                .Select(g => new { g.CategoriaId, g.Descripcion })
                .ToListAsync())
            .Select(g => (g.CategoriaId, g.Descripcion.Trim().ToLowerInvariant()))
            .ToHashSet();

        return delMesAnterior
            .Where(g => !cargados.Contains((g.CategoriaId, g.Descripcion.Trim().ToLowerInvariant())))
            .DistinctBy(g => (g.CategoriaId, g.Descripcion.Trim().ToLowerInvariant()))
            .Select(g => new GastoFijoPropuestoDto(g.Id, g.CategoriaId, g.Categoria, g.Descripcion, g.Importe, g.Fecha,
                MismoDia(g.Fecha, inicio), g.MedioPago, g.Proveedor))
            .ToList();
    }

    public async Task<IReadOnlyList<GastoDto>> CargarFijosAsync(int anio, int mes, CargarGastosFijosRequest request)
    {
        if (request.Gastos.Count == 0) throw new ReglaNegocioException("Elegí al menos un gasto.");
        var (inicio, fin) = Mes(anio, mes);
        var propuestos = (await FijosPendientesAsync(anio, mes)).ToDictionary(p => p.OrigenId);

        var nuevos = new List<Gasto>();
        foreach (var item in request.Gastos)
        {
            if (!propuestos.TryGetValue(item.OrigenId!.Value, out var p))
                throw new ReglaNegocioException("Uno de los gastos ya se cargó este mes o no es un gasto fijo del mes anterior. Actualizá la pantalla.");
            var fecha = item.Fecha!.Value;
            if (fecha < inicio || fecha > fin)
                throw new ReglaNegocioException($"La fecha de \"{p.Descripcion}\" tiene que ser de {inicio.ToString("MMMM yyyy", Ar)}.");
            if (item.Importe <= 0) throw new ReglaNegocioException($"El importe de \"{p.Descripcion}\" debe ser mayor a 0.");

            nuevos.Add(new Gasto
            {
                Fecha = fecha,
                CategoriaId = p.CategoriaId,
                Descripcion = p.Descripcion,
                Importe = Math.Round(item.Importe, 2),
                MedioPago = p.MedioPago,
                Proveedor = p.Proveedor,
                EsFijo = true,
                RegistradoPorId = usuarioActual.IdRequerido,
                FechaRegistro = reloj.AhoraUtc
            });
        }
        db.Gastos.AddRange(nuevos);
        await db.SaveChangesAsync();

        var categorias = propuestos.Values.DistinctBy(p => p.CategoriaId).ToDictionary(p => p.CategoriaId, p => p.Categoria);
        foreach (var g in nuevos)
            historial.Registrar(nameof(Gasto), g.Id, "Alta", $"Gasto fijo de {inicio.ToString("MMMM yyyy", Ar)}: {Describir(g, categorias[g.CategoriaId])}.");
        await db.SaveChangesAsync();

        var ids = nuevos.Select(g => g.Id).ToList();
        return await Proyectar(db.Gastos.AsNoTracking().Where(g => ids.Contains(g.Id)).OrderBy(g => g.Fecha)).ToListAsync();
    }

    // ---------- Categorías ----------

    public async Task<IReadOnlyList<CategoriaGastoDto>> CategoriasAsync() =>
        await db.CategoriasGasto.AsNoTracking()
            .OrderByDescending(c => c.Activa).ThenBy(c => c.Nombre)
            .Select(c => new CategoriaGastoDto(c.Id, c.Nombre, c.Activa, db.Gastos.Count(g => g.CategoriaId == c.Id)))
            .ToListAsync();

    public async Task<CategoriaGastoDto> CrearCategoriaAsync(GuardarCategoriaGastoRequest request)
    {
        var nombre = await ValidarNombreCategoriaAsync(request.Nombre, null);
        var categoria = new CategoriaGasto { Nombre = nombre, Activa = request.Activa };
        db.CategoriasGasto.Add(categoria);
        await db.SaveChangesAsync();
        historial.Registrar(nameof(CategoriaGasto), categoria.Id, "Alta", $"Categoría de gasto '{nombre}'.");
        await db.SaveChangesAsync();
        return new CategoriaGastoDto(categoria.Id, categoria.Nombre, categoria.Activa, 0);
    }

    public async Task<CategoriaGastoDto> EditarCategoriaAsync(int id, GuardarCategoriaGastoRequest request)
    {
        var categoria = await db.CategoriasGasto.FirstOrDefaultAsync(c => c.Id == id)
            ?? throw new NoEncontradoException("La categoría no existe.");
        var nombre = await ValidarNombreCategoriaAsync(request.Nombre, id);

        var cambios = new List<string>();
        if (categoria.Nombre != nombre) cambios.Add($"nombre '{categoria.Nombre}' → '{nombre}'");
        if (categoria.Activa != request.Activa) cambios.Add(request.Activa ? "reactivada" : "desactivada");
        categoria.Nombre = nombre;
        categoria.Activa = request.Activa;
        if (cambios.Count > 0)
            historial.Registrar(nameof(CategoriaGasto), id, "Edicion", $"Categoría de gasto '{nombre}': {string.Join(", ", cambios)}.");
        await db.SaveChangesAsync();
        return new CategoriaGastoDto(id, nombre, categoria.Activa, await db.Gastos.CountAsync(g => g.CategoriaId == id));
    }

    // ---------- Auxiliares ----------

    private IQueryable<GastoDto> Proyectar(IQueryable<Gasto> query) =>
        query.Select(g => new GastoDto(
            g.Id, g.Fecha, g.CategoriaId, g.Categoria.Nombre, g.Descripcion, g.Importe, g.MedioPago, g.Proveedor, g.EsFijo,
            g.Comprobante != null, g.ComprobanteContentType == Archivos.ContentTypePdf,
            g.Estado, g.MotivoAnulacion,
            g.RegistradoPorId == null ? null
                : db.Profesores.Where(p => p.UsuarioId == g.RegistradoPorId).Select(p => p.Nombre + " " + p.Apellido).FirstOrDefault()
                  ?? g.RegistradoPor!.Email,
            g.FechaRegistro));

    private async Task<CategoriaGasto> ValidarAsync(GuardarGastoRequest request, int? categoriaActual)
    {
        var errores = new Dictionary<string, string[]>();
        var fecha = request.Fecha!.Value;
        if (fecha > reloj.Hoy.AddDays(31)) errores["fecha"] = ["La fecha no puede ser de más de un mes en el futuro."];
        if (fecha < reloj.Hoy.AddYears(-5)) errores["fecha"] = ["La fecha es demasiado vieja."];
        if (string.IsNullOrWhiteSpace(request.Descripcion)) errores["descripcion"] = ["Poné una descripción."];
        if (errores.Count > 0) throw new ReglaNegocioException("Revisá los datos del gasto.", errores);

        var categoria = await db.CategoriasGasto.FirstOrDefaultAsync(c => c.Id == request.CategoriaId)
            ?? throw new ReglaNegocioException("La categoría no existe.");
        // Una categoría desactivada no se puede elegir para gastos nuevos, pero los viejos la conservan.
        if (!categoria.Activa && categoria.Id != categoriaActual)
            throw new ReglaNegocioException($"La categoría '{categoria.Nombre}' está desactivada.");
        return categoria;
    }

    private async Task<string> ValidarNombreCategoriaAsync(string nombre, int? id)
    {
        nombre = nombre?.Trim() ?? "";
        if (nombre.Length == 0) throw new ReglaNegocioException("Poné un nombre a la categoría.");
        var repetida = await db.CategoriasGasto.AnyAsync(c => c.Id != id && EF.Functions.ILike(c.Nombre, nombre));
        if (repetida) throw new ReglaNegocioException($"Ya existe la categoría '{nombre}'.");
        return nombre;
    }

    private static (DateOnly Inicio, DateOnly Fin) Mes(int anio, int mes)
    {
        if (anio < 2000 || anio > 2100 || mes < 1 || mes > 12) throw new ReglaNegocioException("El mes no es válido.");
        var inicio = new DateOnly(anio, mes, 1);
        return (inicio, inicio.AddMonths(1).AddDays(-1));
    }

    /// <summary>El mismo día del mes que el anterior (el 31 pasa al último día si el mes es más corto).</summary>
    private static DateOnly MismoDia(DateOnly anterior, DateOnly inicioMes) =>
        new(inicioMes.Year, inicioMes.Month, Math.Min(anterior.Day, DateTime.DaysInMonth(inicioMes.Year, inicioMes.Month)));

    private static string? Limpio(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private static string Describir(Gasto g, string categoria) =>
        $"{g.Fecha:dd/MM/yyyy}, {categoria}, \"{g.Descripcion}\", {g.Importe.ToString("C", Ar)}, {g.MedioPago}" +
        (g.Proveedor is null ? "" : $", {g.Proveedor}") + (g.EsFijo ? ", fijo mensual" : "");
}
