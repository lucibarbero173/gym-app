using Microsoft.Extensions.Options;

namespace GymApp.Api.Services.Common;

/// <summary>
/// Archivos privados (fotos de progreso, comprobantes, fotos de equipos) en una carpeta fuera de wwwroot.
/// Nunca se sirven como archivos estáticos: solo por endpoints que validan permisos.
/// Las claves las arma el servidor (carpeta/socio/guid.ext); nunca vienen del cliente.
/// </summary>
public interface IAlmacenamientoArchivos
{
    /// <summary>Guarda el contenido y devuelve su clave.</summary>
    Task<string> GuardarAsync(string carpeta, int socioId, byte[] contenido, string extension);

    /// <summary>Abre el archivo para lectura, o null si no existe.</summary>
    Stream? Abrir(string clave);

    /// <summary>Borra el archivo, si existe.</summary>
    void Borrar(string clave);
}

public class AlmacenamientoLocal : IAlmacenamientoArchivos
{
    private readonly string _raiz;

    public AlmacenamientoLocal(IOptions<AlmacenamientoOptions> opciones, IWebHostEnvironment env)
    {
        var ruta = opciones.Value.Ruta;
        _raiz = Path.GetFullPath(Path.IsPathRooted(ruta) ? ruta : Path.Combine(env.ContentRootPath, ruta));

        if (!string.IsNullOrEmpty(env.WebRootPath) && _raiz.StartsWith(Path.GetFullPath(env.WebRootPath), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("'Almacenamiento:Ruta' no puede estar dentro de wwwroot: los archivos son privados.");

        Directory.CreateDirectory(_raiz);
    }

    public async Task<string> GuardarAsync(string carpeta, int socioId, byte[] contenido, string extension)
    {
        var clave = $"{carpeta}/{socioId}/{Guid.NewGuid():N}.{extension}";
        var ruta = RutaDe(clave);
        Directory.CreateDirectory(Path.GetDirectoryName(ruta)!);
        await File.WriteAllBytesAsync(ruta, contenido);
        return clave;
    }

    public Stream? Abrir(string clave)
    {
        var ruta = RutaDe(clave);
        return File.Exists(ruta) ? new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.Read, 64 * 1024, useAsync: true) : null;
    }

    public void Borrar(string clave)
    {
        var ruta = RutaDe(clave);
        if (File.Exists(ruta)) File.Delete(ruta);
    }

    /// <summary>Resuelve la clave dentro de la raíz; rechaza cualquier intento de salir de ella.</summary>
    private string RutaDe(string clave)
    {
        var ruta = Path.GetFullPath(Path.Combine(_raiz, clave));
        if (!ruta.StartsWith(_raiz + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Clave de archivo inválida.");
        return ruta;
    }
}

/// <summary>Archivo recibido en un pedido (el controller lo arma desde el IFormFile).</summary>
public record ArchivoEntrada(Stream Contenido, long Tamanio);

/// <summary>Archivo privado listo para devolver.</summary>
public record ArchivoSalida(Stream Contenido, string ContentType);

public static class Archivos
{
    public const string ContentTypePdf = "application/pdf";
    public const string ContentTypeJpeg = "image/jpeg";

    /// <summary>Lee el archivo subido validando que no esté vacío ni supere el máximo.</summary>
    public static async Task<byte[]> LeerAsync(ArchivoEntrada archivo, int maximoMb)
    {
        var maximo = maximoMb * 1024L * 1024L;
        if (archivo.Tamanio <= 0) throw new ReglaNegocioException("El archivo está vacío.");
        if (archivo.Tamanio > maximo) throw new ReglaNegocioException($"El archivo supera los {maximoMb} MB.");

        using var memoria = new MemoryStream((int)archivo.Tamanio);
        await archivo.Contenido.CopyToAsync(memoria);
        if (memoria.Length > maximo) throw new ReglaNegocioException($"El archivo supera los {maximoMb} MB.");
        return memoria.ToArray();
    }

    /// <summary>True si el contenido empieza con la firma de un PDF.</summary>
    public static bool EsPdf(byte[] contenido) =>
        contenido.Length > 5 && contenido[0] == '%' && contenido[1] == 'P' && contenido[2] == 'D' && contenido[3] == 'F' && contenido[4] == '-';
}
