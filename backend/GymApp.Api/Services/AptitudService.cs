using GymApp.Api.Data;
using GymApp.Api.DTOs;
using GymApp.Api.Models;
using GymApp.Api.Services.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GymApp.Api.Services;

/// <summary>
/// Certificados de aptitud física. El socio lo sube y queda pendiente hasta que el admin lo revisa;
/// el admin también puede cargarlo directo (queda aprobado). Lo ven el socio y el admin, nunca el profesor.
/// </summary>
public interface IAptitudService
{
    // Socio autenticado
    Task<AptoDto> MiAptoAsync();
    Task<AptoDto> SubirMioAsync(ArchivoEntrada archivo, DateOnly vencimiento);
    Task<ArchivoSalida> AbrirMioAsync(int certificadoId);

    // Administrador
    Task<AptoDto> ObtenerAsync(int socioId);
    Task<AptoDto> SubirAsync(int socioId, ArchivoEntrada archivo, DateOnly vencimiento);
    Task<AptoDto> AprobarAsync(int certificadoId, DateOnly vencimiento);
    Task<AptoDto> RechazarAsync(int certificadoId, string motivo);
    Task<IReadOnlyList<CertificadoPendienteDto>> PendientesAsync();
    Task<ArchivoSalida> AbrirAsync(int certificadoId);

    /// <summary>Situación del apto de un socio (para el dashboard).</summary>
    Task<AptoDto> SituacionAsync(int socioId);
}

public class AptitudService(
    AppDbContext db,
    ISocioService socios,
    IUsuarioActual usuarioActual,
    IHistorialService historial,
    INotificacionService notificaciones,
    IAlmacenamientoArchivos almacenamiento,
    IProcesadorImagenes imagenes,
    IReloj reloj,
    IOptions<GimnasioOptions> gimnasio,
    IOptions<AlmacenamientoOptions> opcionesAlmacenamiento) : IAptitudService
{
    private const string Carpeta = "certificados";
    /// <summary>Los certificados en foto se guardan más grandes que las fotos de progreso, para que se lean.</summary>
    private const int LadoImagen = 2400;

    private async Task<int> SocioActualAsync() => await socios.ObtenerIdPorUsuarioAsync(usuarioActual.IdRequerido);

    // ---------- Socio ----------

    public async Task<AptoDto> MiAptoAsync() => await SituacionAsync(await SocioActualAsync());

    public async Task<AptoDto> SubirMioAsync(ArchivoEntrada archivo, DateOnly vencimiento)
    {
        var socioId = await SocioActualAsync();
        ValidarVencimiento(vencimiento);
        var (clave, contentType) = await GuardarArchivoAsync(socioId, archivo);

        // Si ya había uno pendiente, el nuevo lo reemplaza (el anterior nunca se aprobó: se borra).
        var anteriores = await db.CertificadosAptitud
            .Where(c => c.SocioId == socioId && c.Estado == EstadoCertificado.Pendiente).ToListAsync();
        db.CertificadosAptitud.RemoveRange(anteriores);

        var certificado = Nuevo(socioId, vencimiento, clave, contentType, EstadoCertificado.Pendiente);
        db.CertificadosAptitud.Add(certificado);
        historial.Registrar(nameof(Socio), socioId, "CertificadoSubido",
            $"El socio subió un certificado de aptitud física (vence el {vencimiento:dd/MM/yyyy}). Pendiente de revisión.", socioId);

        await GuardarOLimpiarAsync(clave);
        foreach (var a in anteriores) almacenamiento.Borrar(a.Archivo);

        // Aviso a la administración para que lo revise (el que reemplazó ya no hace falta revisarlo).
        foreach (var a in anteriores) await notificaciones.ResolverAsync(ClaveRevisar(a.Id));
        var nombre = await db.Socios.Where(s => s.Id == socioId).Select(s => s.Nombre + " " + s.Apellido).FirstAsync();
        var admins = await notificaciones.AdministradoresAsync();
        await notificaciones.AgregarAsync(admins.Select(admin => new NuevaNotificacion(admin, TipoNotificacion.AptoParaRevisar,
            "Certificado para revisar", $"{nombre} subió su apto físico (vence el {vencimiento:dd/MM/yyyy}).",
            $"/admin/socios/{socioId}", ClaveRevisar(certificado.Id), socioId)).ToList());
        await db.SaveChangesAsync();
        return await SituacionAsync(socioId);
    }

    public async Task<ArchivoSalida> AbrirMioAsync(int certificadoId)
    {
        var socioId = await SocioActualAsync();
        var certificado = await db.CertificadosAptitud.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == certificadoId && c.SocioId == socioId)
            ?? throw new NoEncontradoException("El certificado no existe.");
        return Abrir(certificado);
    }

    // ---------- Administrador ----------

    public async Task<AptoDto> ObtenerAsync(int socioId)
    {
        await ValidarSocioAsync(socioId);
        return await SituacionAsync(socioId);
    }

    public async Task<AptoDto> SubirAsync(int socioId, ArchivoEntrada archivo, DateOnly vencimiento)
    {
        var socio = await db.Socios.FirstOrDefaultAsync(s => s.Id == socioId)
            ?? throw new NoEncontradoException("El socio no existe.");
        ValidarVencimiento(vencimiento);
        var (clave, contentType) = await GuardarArchivoAsync(socioId, archivo);

        var certificado = Nuevo(socioId, vencimiento, clave, contentType, EstadoCertificado.Aprobado);
        certificado.FechaRevision = reloj.AhoraUtc;
        certificado.RevisadoPorId = usuarioActual.IdRequerido;
        db.CertificadosAptitud.Add(certificado);
        ActualizarVencimiento(socio, vencimiento, "cargado por administración");

        await GuardarOLimpiarAsync(clave);
        return await SituacionAsync(socioId);
    }

    public async Task<AptoDto> AprobarAsync(int certificadoId, DateOnly vencimiento)
    {
        var certificado = await PendienteAsync(certificadoId);
        ValidarVencimiento(vencimiento);

        certificado.Estado = EstadoCertificado.Aprobado;
        certificado.Vencimiento = vencimiento;
        certificado.FechaRevision = reloj.AhoraUtc;
        certificado.RevisadoPorId = usuarioActual.IdRequerido;
        ActualizarVencimiento(certificado.Socio, vencimiento, "certificado aprobado");
        await AvisarRevisionAsync(certificado, TipoNotificacion.AptoAprobado, "Aprobamos tu apto físico",
            $"Ya quedó cargado: vence el {vencimiento:dd/MM/yyyy}.");

        await db.SaveChangesAsync();
        return await SituacionAsync(certificado.SocioId);
    }

    public async Task<AptoDto> RechazarAsync(int certificadoId, string motivo)
    {
        if (string.IsNullOrWhiteSpace(motivo)) throw new ReglaNegocioException("Indicá el motivo del rechazo.");
        if (motivo.Length > 300) throw new ReglaNegocioException("El motivo no puede superar los 300 caracteres.");
        var certificado = await PendienteAsync(certificadoId);

        certificado.Estado = EstadoCertificado.Rechazado;
        certificado.MotivoRechazo = motivo.Trim();
        certificado.FechaRevision = reloj.AhoraUtc;
        certificado.RevisadoPorId = usuarioActual.IdRequerido;
        historial.Registrar(nameof(CertificadoAptitud), certificado.Id, "Rechazo",
            $"Certificado de aptitud física rechazado: {certificado.MotivoRechazo}", certificado.SocioId);
        await AvisarRevisionAsync(certificado, TipoNotificacion.AptoRechazado, "Tu apto físico no fue aprobado",
            $"Motivo: {certificado.MotivoRechazo}. Subí uno nuevo desde Evolución.");

        await db.SaveChangesAsync();
        return await SituacionAsync(certificado.SocioId);
    }

    public async Task<IReadOnlyList<CertificadoPendienteDto>> PendientesAsync() =>
        await db.CertificadosAptitud.AsNoTracking()
            .Where(c => c.Estado == EstadoCertificado.Pendiente)
            .OrderBy(c => c.FechaSubida)
            .Select(c => new CertificadoPendienteDto(c.Id, c.SocioId, c.Socio.Nombre + " " + c.Socio.Apellido,
                c.Vencimiento, c.ContentType == Archivos.ContentTypePdf, c.FechaSubida))
            .ToListAsync();

    public async Task<ArchivoSalida> AbrirAsync(int certificadoId)
    {
        var certificado = await db.CertificadosAptitud.AsNoTracking().FirstOrDefaultAsync(c => c.Id == certificadoId)
            ?? throw new NoEncontradoException("El certificado no existe.");
        return Abrir(certificado);
    }

    // ---------- Comunes ----------

    public async Task<AptoDto> SituacionAsync(int socioId)
    {
        var vencimiento = await db.Socios.Where(s => s.Id == socioId).Select(s => s.AptoFisicoVencimiento).FirstOrDefaultAsync();
        var certificados = await db.CertificadosAptitud.AsNoTracking()
            .Where(c => c.SocioId == socioId)
            .OrderByDescending(c => c.FechaSubida)
            .Select(c => new CertificadoDto(c.Id, c.Vencimiento, c.Estado, c.ContentType == Archivos.ContentTypePdf,
                c.FechaSubida, c.SubidoPorId == c.Socio.UsuarioId, c.FechaRevision, c.MotivoRechazo))
            .ToListAsync();

        var hoy = reloj.Hoy;
        var situacion = vencimiento switch
        {
            null => "SinCargar",
            var v when v < hoy => "Vencido",
            var v when v.Value.DayNumber - hoy.DayNumber <= gimnasio.Value.DiasAvisoVencimiento => "PorVencer",
            _ => "Vigente"
        };

        return new AptoDto(situacion, vencimiento, certificados.FirstOrDefault(c => c.Estado == EstadoCertificado.Pendiente), certificados);
    }

    private void ValidarVencimiento(DateOnly vencimiento)
    {
        var hoy = reloj.Hoy;
        if (vencimiento < hoy) throw new ReglaNegocioException("El certificado ya está vencido: el vencimiento tiene que ser hoy o una fecha futura.");
        if (vencimiento > hoy.AddYears(3)) throw new ReglaNegocioException("El vencimiento no puede ser a más de 3 años.");
    }

    private async Task ValidarSocioAsync(int socioId)
    {
        if (!await db.Socios.AnyAsync(s => s.Id == socioId)) throw new NoEncontradoException("El socio no existe.");
    }

    private async Task<CertificadoAptitud> PendienteAsync(int certificadoId)
    {
        var certificado = await db.CertificadosAptitud.Include(c => c.Socio).FirstOrDefaultAsync(c => c.Id == certificadoId)
            ?? throw new NoEncontradoException("El certificado no existe.");
        if (certificado.Estado != EstadoCertificado.Pendiente)
            throw new ReglaNegocioException("El certificado ya fue revisado.");
        return certificado;
    }

    private static string ClaveRevisar(int certificadoId) => $"AptoRevisar:{certificadoId}";

    /// <summary>Avisa al socio el resultado y da por resuelto el aviso de revisión de los administradores.</summary>
    private async Task AvisarRevisionAsync(CertificadoAptitud certificado, TipoNotificacion tipo, string titulo, string mensaje)
    {
        await notificaciones.AgregarAsync([new NuevaNotificacion(certificado.Socio.UsuarioId, tipo, titulo, mensaje,
            "/socio/evolucion?tab=apto", $"AptoRevision:{certificado.Id}", certificado.SocioId)]);
        await notificaciones.ResolverAsync(ClaveRevisar(certificado.Id));
    }

    /// <summary>El vencimiento del socio es el del certificado aprobado que vence más tarde.</summary>
    private void ActualizarVencimiento(Socio socio, DateOnly vencimiento, string origen)
    {
        if (socio.AptoFisicoVencimiento is { } actual && actual >= vencimiento) return;
        var antes = socio.AptoFisicoVencimiento?.ToString("dd/MM/yyyy") ?? "sin cargar";
        socio.AptoFisicoVencimiento = vencimiento;
        historial.Registrar(nameof(Socio), socio.Id, "AptoFisico",
            $"Vencimiento del apto físico: {antes} → {vencimiento:dd/MM/yyyy} ({origen}).", socio.Id);
    }

    private CertificadoAptitud Nuevo(int socioId, DateOnly vencimiento, string clave, string contentType, EstadoCertificado estado) => new()
    {
        SocioId = socioId,
        Vencimiento = vencimiento,
        Estado = estado,
        Archivo = clave,
        ContentType = contentType,
        FechaSubida = reloj.AhoraUtc,
        SubidoPorId = usuarioActual.IdRequerido
    };

    /// <summary>Acepta PDF (se guarda tal cual) o una foto (se re-codifica sin metadatos).</summary>
    private async Task<(string Clave, string ContentType)> GuardarArchivoAsync(int socioId, ArchivoEntrada archivo)
    {
        var contenido = await Archivos.LeerAsync(archivo, opcionesAlmacenamiento.Value.MaximoMb);
        if (Archivos.EsPdf(contenido))
            return (await almacenamiento.GuardarAsync(Carpeta, socioId, contenido, "pdf"), Archivos.ContentTypePdf);
        if (imagenes.EsImagen(contenido))
        {
            var imagen = imagenes.AJpeg(contenido, LadoImagen, 88);
            return (await almacenamiento.GuardarAsync(Carpeta, socioId, imagen.Contenido, "jpg"), Archivos.ContentTypeJpeg);
        }
        throw new ReglaNegocioException("Subí el certificado en PDF o como foto (JPG, PNG o WebP).");
    }

    private async Task GuardarOLimpiarAsync(string clave)
    {
        try
        {
            await db.SaveChangesAsync();
        }
        catch
        {
            almacenamiento.Borrar(clave);
            throw;
        }
    }

    private ArchivoSalida Abrir(CertificadoAptitud certificado)
    {
        var stream = almacenamiento.Abrir(certificado.Archivo)
            ?? throw new NoEncontradoException("No se encontró el archivo del certificado.");
        return new ArchivoSalida(stream, certificado.ContentType);
    }
}
