using AndesiteAvaloniaApp.Helpers.NoteExporter;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Png;
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace AndesiteAvaloniaApp.Helpers.NoteExporter;

internal sealed record PreparedImage(byte[] Bytes, int PixelWidth, int PixelHeight);

internal static class ImageProcessor
{
    public static async Task<PreparedImage> LoadAsPngAsync(string source, CancellationToken cancellationToken)
    {
        var path = DocumentParser.ResolveImagePath(source);
        if (!File.Exists(path)) throw new FileNotFoundException("Файл изображения не найден.", path);
        await using var input = File.OpenRead(path);
        using var image = await Image.LoadAsync(input, cancellationToken);
        await using var output = new MemoryStream();
        await image.SaveAsync(output, new PngEncoder(), cancellationToken);
        return new PreparedImage(output.ToArray(), image.Width, image.Height);
    }

    public static (long WidthEmu, long HeightEmu) GetDocxSize(PreparedImage image, int? requestedWidthPx, float maxWidthPoints)
    {
        var widthPoints = requestedWidthPx is > 0 ? requestedWidthPx.Value * 0.75 : image.PixelWidth * 0.75;
        widthPoints = Math.Min(widthPoints, maxWidthPoints);
        var heightPoints = widthPoints * image.PixelHeight / (double)image.PixelWidth;
        const double emuPerPoint = 12700;
        return ((long)(widthPoints * emuPerPoint), (long)(heightPoints * emuPerPoint));
    }

    public static (float Width, float Height) GetPdfSize(PreparedImage image, int? requestedWidthPx, float maxWidthPoints)
    {
        var width = requestedWidthPx is > 0 ? requestedWidthPx.Value * 0.75f : image.PixelWidth * 0.75f;
        width = Math.Min(width, maxWidthPoints);
        return (width, width * image.PixelHeight / image.PixelWidth);
    }
}
