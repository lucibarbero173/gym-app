using GymApp.Api.Data;
using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GymApp.Api.Services;

/// <summary>
/// Evolución del socio: peso, medidas y fotos de progreso. Son datos de salud: solo los ve el propio socio.
/// Única excepción: sus profesores ven las fotos si el socio activó "compartir mis fotos".
/// </summary>
public interface IEvolucionService
{
    // Socio autenticado
    Task<EvolucionDto> ObtenerAsync();
    /// <summary>Guarda la medición del día: si ya hay una en esa fecha, la reemplaza.</summary>
    Task<MedicionDto> GuardarMedicionAsync(GuardarMedicionRequest request);
    Task<MedicionDto> EditarMedicionAsync(int id, GuardarMedicionRequest request);
    Task BorrarMedicionAsync(int id);

    Task<IReadOnlyList<FotoDto>> ListarFotosAsync();
    Task<FotoDto> SubirFotoAsync(ArchivoEntrada archivo, DateOnly? fecha, PoseFoto pose);
    Task<ArchivoSalida> AbrirFotoAsync(int id, bool miniatura);
    /// <summary>Borra la foto y su archivo de verdad (no es un borrado lógico: es un dato sensible).</summary>
    Task BorrarFotoAsync(int id);

    Task<PrivacidadDto> ObtenerPrivacidadAsync();
    Task<PrivacidadDto> GuardarPrivacidadAsync(PrivacidadDto request);

    // Profesor (solo si el socio compartió sus fotos y es su alumno)
    Task<IReadOnlyList<FotoDto>> ListarFotosDeAlumnoAsync(int socioId);
    Task<ArchivoSalida> AbrirFotoDeAlumnoAsync(int socioId, int fotoId, bool miniatura);
}

public class EvolucionService(
    AppDbContext db,
    ISocioService socios,
    IProfesorService profesores,
    IObjetivoService objetivos,
    IUsuarioActual usuarioActual,
    IAlmacenamientoArchivos almacenamiento,
    IProcesadorImagenes imagenes,
    IReloj reloj,
    IOptions<AlmacenamientoOptions> opcionesAlmacenamiento) : IEvolucionService
{
    private const string CarpetaFotos = "fotos";
    private const int LadoFoto = 1600;
    private const int LadoMiniatura = 480;

    private async Task<int> SocioActualAsync() => await socios.ObtenerIdPorUsuarioAsync(usuarioActual.IdRequerido);

    // ---------- Mediciones ----------

    public async Task<EvolucionDto> ObtenerAsync()
    {
        var socioId = await SocioActualAsync();
        var mediciones = await db.MedicionesCorporales.AsNoTracking()
            .Where(m => m.SocioId == socioId)
            .OrderBy(m => m.Fecha)
            .Select(m => ADto(m))
            .ToListAsync();

        // Comparación mensual: el último valor de cada medida dentro de cada mes.
        var meses = mediciones
            .GroupBy(m => (m.Fecha.Year, m.Fecha.Month))
            .OrderBy(g => g.Key)
            .Select(g => new MesEvolucionDto(
                g.Key.Year, g.Key.Month,
                Ultimo(g, m => m.Peso), Ultimo(g, m => m.Cintura), Ultimo(g, m => m.Cadera),
                Ultimo(g, m => m.Pecho), Ultimo(g, m => m.Brazo), Ultimo(g, m => m.Pierna),
                g.Count()))
            .ToList();

        return new EvolucionDto(mediciones, meses);
    }

    public async Task<MedicionDto> GuardarMedicionAsync(GuardarMedicionRequest request)
    {
        var socioId = await SocioActualAsync();
        Validar(request);

        var medicion = await db.MedicionesCorporales.FirstOrDefaultAsync(m => m.SocioId == socioId && m.Fecha == request.Fecha);
        if (medicion is null)
        {
            medicion = new MedicionCorporal { SocioId = socioId, Fecha = request.Fecha };
            db.MedicionesCorporales.Add(medicion);
        }

        Aplicar(medicion, request);
        await db.SaveChangesAsync();
        await objetivos.RevisarPesoAsync(socioId);
        return ADto(medicion);
    }

    public async Task<MedicionDto> EditarMedicionAsync(int id, GuardarMedicionRequest request)
    {
        var socioId = await SocioActualAsync();
        Validar(request);

        var medicion = await db.MedicionesCorporales.FirstOrDefaultAsync(m => m.Id == id && m.SocioId == socioId)
            ?? throw new NoEncontradoException("La medición no existe.");
        if (medicion.Fecha != request.Fecha &&
            await db.MedicionesCorporales.AnyAsync(m => m.SocioId == socioId && m.Fecha == request.Fecha && m.Id != id))
            throw new ReglaNegocioException("Ya tenés una medición en esa fecha. Editá esa.");

        medicion.Fecha = request.Fecha;
        Aplicar(medicion, request);
        await db.SaveChangesAsync();
        await objetivos.RevisarPesoAsync(socioId);
        return ADto(medicion);
    }

    public async Task BorrarMedicionAsync(int id)
    {
        var socioId = await SocioActualAsync();
        var borradas = await db.MedicionesCorporales.Where(m => m.Id == id && m.SocioId == socioId).ExecuteDeleteAsync();
        if (borradas == 0) throw new NoEncontradoException("La medición no existe.");
    }

    private void Validar(GuardarMedicionRequest r)
    {
        var hoy = reloj.Hoy;
        if (r.Fecha > hoy) throw new ReglaNegocioException("La fecha no puede ser futura.");
        if (r.Fecha < hoy.AddYears(-10)) throw new ReglaNegocioException("La fecha es demasiado antigua.");

        if (r.Peso is null && r.Cintura is null && r.Cadera is null && r.Pecho is null && r.Brazo is null && r.Pierna is null)
            throw new ReglaNegocioException("Cargá al menos el peso o una medida.");

        var errores = new Dictionary<string, string[]>();
        void Rango(string campo, decimal? valor, decimal min, decimal max, string unidad)
        {
            if (valor is { } v && (v < min || v > max))
                errores[campo] = [$"Tiene que estar entre {min} y {max} {unidad}."];
        }
        Rango("peso", r.Peso, 20, 350, "kg");
        Rango("cintura", r.Cintura, 30, 250, "cm");
        Rango("cadera", r.Cadera, 30, 250, "cm");
        Rango("pecho", r.Pecho, 30, 250, "cm");
        Rango("brazo", r.Brazo, 10, 100, "cm");
        Rango("pierna", r.Pierna, 20, 150, "cm");
        if (r.Nota?.Length > 300) errores["nota"] = ["Máximo 300 caracteres."];
        if (errores.Count > 0) throw new ReglaNegocioException("Revisá los valores cargados.", errores);
    }

    private void Aplicar(MedicionCorporal m, GuardarMedicionRequest r)
    {
        static decimal? Redondear(decimal? v) => v is { } x ? Math.Round(x, 1) : null;
        m.Peso = Redondear(r.Peso);
        m.Cintura = Redondear(r.Cintura);
        m.Cadera = Redondear(r.Cadera);
        m.Pecho = Redondear(r.Pecho);
        m.Brazo = Redondear(r.Brazo);
        m.Pierna = Redondear(r.Pierna);
        m.Nota = string.IsNullOrWhiteSpace(r.Nota) ? null : r.Nota.Trim();
        m.FechaRegistro = reloj.AhoraUtc;
    }

    private static MedicionDto ADto(MedicionCorporal m) =>
        new(m.Id, m.Fecha, m.Peso, m.Cintura, m.Cadera, m.Pecho, m.Brazo, m.Pierna, m.Nota);

    private static decimal? Ultimo(IEnumerable<MedicionDto> mes, Func<MedicionDto, decimal?> campo) =>
        mes.Where(m => campo(m) is not null).OrderByDescending(m => m.Fecha).Select(campo).FirstOrDefault();

    // ---------- Fotos ----------

    public async Task<IReadOnlyList<FotoDto>> ListarFotosAsync() => await FotosDeAsync(await SocioActualAsync());

    public async Task<FotoDto> SubirFotoAsync(ArchivoEntrada archivo, DateOnly? fecha, PoseFoto pose)
    {
        var socioId = await SocioActualAsync();
        var hoy = reloj.Hoy;
        var dia = fecha ?? hoy;
        if (dia > hoy) throw new ReglaNegocioException("La fecha no puede ser futura.");
        if (!Enum.IsDefined(pose)) throw new ReglaNegocioException("La pose no es válida.");

        var contenido = await Archivos.LeerAsync(archivo, opcionesAlmacenamiento.Value.MaximoMb);
        if (!imagenes.EsImagen(contenido))
            throw new ReglaNegocioException("El archivo no es una imagen válida. Subí una foto JPG, PNG o WebP.");

        // Re-codificar descarta el EXIF (ubicación GPS, modelo del celular...).
        var grande = imagenes.AJpeg(contenido, LadoFoto);
        var chica = imagenes.AJpeg(contenido, LadoMiniatura, 80);

        var foto = new FotoProgreso
        {
            SocioId = socioId,
            Fecha = dia,
            Pose = pose,
            Ancho = grande.Ancho,
            Alto = grande.Alto,
            FechaSubida = reloj.AhoraUtc,
            Archivo = await almacenamiento.GuardarAsync(CarpetaFotos, socioId, grande.Contenido, "jpg"),
            Miniatura = await almacenamiento.GuardarAsync(CarpetaFotos, socioId, chica.Contenido, "jpg")
        };

        db.FotosProgreso.Add(foto);
        try
        {
            await db.SaveChangesAsync();
        }
        catch
        {
            // Si no se pudo registrar, no dejar archivos huérfanos.
            almacenamiento.Borrar(foto.Archivo);
            almacenamiento.Borrar(foto.Miniatura);
            throw;
        }

        return new FotoDto(foto.Id, foto.Fecha, foto.Pose, foto.Ancho, foto.Alto);
    }

    public async Task<ArchivoSalida> AbrirFotoAsync(int id, bool miniatura) =>
        await AbrirAsync(await SocioActualAsync(), id, miniatura);

    public async Task BorrarFotoAsync(int id)
    {
        var socioId = await SocioActualAsync();
        var foto = await db.FotosProgreso.FirstOrDefaultAsync(f => f.Id == id && f.SocioId == socioId)
            ?? throw new NoEncontradoException("La foto no existe.");

        db.FotosProgreso.Remove(foto);
        await db.SaveChangesAsync();
        almacenamiento.Borrar(foto.Archivo);
        almacenamiento.Borrar(foto.Miniatura);
    }

    // ---------- Privacidad ----------

    public async Task<PrivacidadDto> ObtenerPrivacidadAsync()
    {
        var socioId = await SocioActualAsync();
        var compartir = await db.Socios.Where(s => s.Id == socioId).Select(s => s.CompartirFotosConProfesores).FirstAsync();
        return new PrivacidadDto(compartir);
    }

    public async Task<PrivacidadDto> GuardarPrivacidadAsync(PrivacidadDto request)
    {
        var socioId = await SocioActualAsync();
        await db.Socios.Where(s => s.Id == socioId)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.CompartirFotosConProfesores, request.CompartirFotosConProfesores));
        return request;
    }

    // ---------- Profesor ----------

    public async Task<IReadOnlyList<FotoDto>> ListarFotosDeAlumnoAsync(int socioId)
    {
        await ValidarAccesoProfesorAsync(socioId);
        return await FotosDeAsync(socioId);
    }

    public async Task<ArchivoSalida> AbrirFotoDeAlumnoAsync(int socioId, int fotoId, bool miniatura)
    {
        await ValidarAccesoProfesorAsync(socioId);
        return await AbrirAsync(socioId, fotoId, miniatura);
    }

    /// <summary>El profe ve las fotos solo de sus alumnos, y solo si el socio decidió compartirlas.</summary>
    private async Task ValidarAccesoProfesorAsync(int socioId)
    {
        var profesorId = await profesores.IdActualAsync();
        var socio = await db.Socios.AsNoTracking().Where(s => s.Id == socioId)
            .Select(s => new
            {
                s.CompartirFotosConProfesores,
                EsAlumno = db.Rutinas.Any(r => r.SocioId == s.Id && r.ProfesorId == profesorId)
            })
            .FirstOrDefaultAsync()
            ?? throw new NoEncontradoException("El socio no existe.");

        if (!socio.EsAlumno || !socio.CompartirFotosConProfesores)
            throw new SinPermisoException("El socio no compartió sus fotos con vos.");
    }

    // ---------- Comunes ----------

    private async Task<IReadOnlyList<FotoDto>> FotosDeAsync(int socioId) =>
        await db.FotosProgreso.AsNoTracking()
            .Where(f => f.SocioId == socioId)
            .OrderByDescending(f => f.Fecha).ThenByDescending(f => f.Id)
            .Select(f => new FotoDto(f.Id, f.Fecha, f.Pose, f.Ancho, f.Alto))
            .ToListAsync();

    private async Task<ArchivoSalida> AbrirAsync(int socioId, int fotoId, bool miniatura)
    {
        var foto = await db.FotosProgreso.AsNoTracking().FirstOrDefaultAsync(f => f.Id == fotoId && f.SocioId == socioId)
            ?? throw new NoEncontradoException("La foto no existe.");
        var stream = almacenamiento.Abrir(miniatura ? foto.Miniatura : foto.Archivo)
            ?? throw new NoEncontradoException("No se encontró el archivo de la foto.");
        return new ArchivoSalida(stream, Archivos.ContentTypeJpeg);
    }
}
