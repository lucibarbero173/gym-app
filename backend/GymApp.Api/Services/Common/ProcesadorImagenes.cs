using SkiaSharp;

namespace GymApp.Api.Services.Common;

public record ImagenProcesada(byte[] Contenido, int Ancho, int Alto);

/// <summary>
/// Re-codifica las imágenes subidas a JPEG: endereza según la orientación EXIF, las achica y descarta
/// todos los metadatos (incluida la ubicación GPS que guardan los celulares).
/// </summary>
public interface IProcesadorImagenes
{
    /// <summary>True si el contenido es una imagen que se puede decodificar (JPEG, PNG, WebP, GIF, BMP).</summary>
    bool EsImagen(byte[] contenido);

    /// <summary>Re-codifica la imagen con el lado mayor limitado a <paramref name="ladoMaximo"/> píxeles.</summary>
    ImagenProcesada AJpeg(byte[] contenido, int ladoMaximo, int calidad = 85);
}

public class ProcesadorImagenes : IProcesadorImagenes
{
    /// <summary>Límite de píxeles de la imagen original, para que una imagen "bomba" no agote la memoria.</summary>
    private const long MaximoPixeles = 60_000_000;

    public bool EsImagen(byte[] contenido)
    {
        using var datos = SKData.CreateCopy(contenido);
        using var codec = SKCodec.Create(datos);
        return codec is not null && codec.Info.Width > 0 && codec.Info.Height > 0;
    }

    public ImagenProcesada AJpeg(byte[] contenido, int ladoMaximo, int calidad = 85)
    {
        using var datos = SKData.CreateCopy(contenido);
        using var codec = SKCodec.Create(datos)
            ?? throw new ReglaNegocioException("El archivo no es una imagen válida. Subí una foto JPG, PNG o WebP.");

        if ((long)codec.Info.Width * codec.Info.Height > MaximoPixeles)
            throw new ReglaNegocioException("La imagen es demasiado grande.");

        var info = new SKImageInfo(codec.Info.Width, codec.Info.Height, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var original = new SKBitmap(info);
        var resultado = codec.GetPixels(info, original.GetPixels());
        if (resultado is not (SKCodecResult.Success or SKCodecResult.IncompleteInput))
            throw new ReglaNegocioException("No se pudo leer la imagen. Probá con otra foto.");

        using var derecha = Enderezar(original, codec.EncodedOrigin);

        // Achicar manteniendo la proporción.
        var escala = Math.Min(1.0, (double)ladoMaximo / Math.Max(derecha.Width, derecha.Height));
        var ancho = Math.Max(1, (int)Math.Round(derecha.Width * escala));
        var alto = Math.Max(1, (int)Math.Round(derecha.Height * escala));

        using var superficie = SKSurface.Create(new SKImageInfo(ancho, alto, SKColorType.Rgba8888, SKAlphaType.Premul));
        var lienzo = superficie.Canvas;
        lienzo.Clear(SKColors.White); // las PNG con transparencia quedan sobre blanco
        using (var imagen = SKImage.FromBitmap(derecha))
            lienzo.DrawImage(imagen, new SKRect(0, 0, ancho, alto), new SKSamplingOptions(SKCubicResampler.Mitchell));

        using var final = superficie.Snapshot();
        using var jpeg = final.Encode(SKEncodedImageFormat.Jpeg, calidad);
        return new ImagenProcesada(jpeg.ToArray(), ancho, alto);
    }

    /// <summary>Aplica la orientación EXIF a los píxeles (después el EXIF se descarta).</summary>
    private static SKBitmap Enderezar(SKBitmap origen, SKEncodedOrigin orientacion)
    {
        if (orientacion is SKEncodedOrigin.TopLeft or SKEncodedOrigin.Default)
            return origen.Copy();

        var rota = orientacion is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
        var destino = new SKBitmap(rota ? origen.Height : origen.Width, rota ? origen.Width : origen.Height, origen.ColorType, origen.AlphaType);
        using var lienzo = new SKCanvas(destino);
        var w = destino.Width;
        var h = destino.Height;

        switch (orientacion)
        {
            case SKEncodedOrigin.TopRight: lienzo.Scale(-1, 1, w / 2f, 0); break;
            case SKEncodedOrigin.BottomRight: lienzo.RotateDegrees(180, w / 2f, h / 2f); break;
            case SKEncodedOrigin.BottomLeft: lienzo.Scale(1, -1, 0, h / 2f); break;
            case SKEncodedOrigin.LeftTop: lienzo.Translate(w, 0); lienzo.RotateDegrees(90); lienzo.Scale(1, -1, 0, origen.Height / 2f); break;
            case SKEncodedOrigin.RightTop: lienzo.Translate(w, 0); lienzo.RotateDegrees(90); break;
            case SKEncodedOrigin.RightBottom: lienzo.Translate(w, 0); lienzo.RotateDegrees(90); lienzo.Scale(-1, 1, origen.Width / 2f, 0); break;
            case SKEncodedOrigin.LeftBottom: lienzo.Translate(0, h); lienzo.RotateDegrees(270); break;
        }

        using var imagen = SKImage.FromBitmap(origen);
        lienzo.DrawImage(imagen, 0, 0, new SKSamplingOptions(SKFilterMode.Nearest));
        return destino;
    }
}
