using GymApp.Api.Services.Common;
using Microsoft.AspNetCore.Mvc;

namespace GymApp.Api.Controllers;

public static class ArchivoPrivado
{
    /// <summary>Tamaño máximo del pedido de subida (el archivo, más el resto del formulario).</summary>
    public const long LimitePedido = 12 * 1024 * 1024;

    /// <summary>Devuelve un archivo privado: que no quede en ninguna caché y que el navegador no adivine el tipo.</summary>
    public static FileStreamResult Devolver(this ControllerBase controller, ArchivoSalida archivo)
    {
        var headers = controller.Response.Headers;
        headers.CacheControl = "private, no-store";
        headers.XContentTypeOptions = "nosniff";
        headers.ContentDisposition = "inline";
        return controller.File(archivo.Contenido, archivo.ContentType);
    }

    public static ArchivoEntrada AEntrada(this IFormFile archivo) => new(archivo.OpenReadStream(), archivo.Length);
}
