using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AndesiteAvaloniaApp.Helpers.NoteExporter;

public sealed class ExportResult
{
    public bool Success { get; init; }
    public string? OutputPath { get; init; }
    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();
}

public sealed class NoteExporterOptions
{
    /// <summary>Maximum image width in document points. DOCX and PDF use the same limit.</summary>
    public float MaxImageWidthPoints { get; set; } = 450;
    public string FontFamily { get; set; } = "Lato";
    public float BodyFontSize { get; set; } = 11;
    public float Heading1FontSize { get; set; } = 22;
    public float Heading2FontSize { get; set; } = 18;
    public float Heading3FontSize { get; set; } = 15;
    public string PageSize { get; set; } = "A4";
    public float PageMarginPoints { get; set; } = 48;
    public string? MissingImageText { get; set; } = "[Изображение недоступно]";
}

public interface INoteExporter
{
    Task<ExportResult> ExportWordAsync(string json, string outputPath, CancellationToken cancellationToken = default);
    Task<ExportResult> ExportPdfAsync(string json, string outputPath, CancellationToken cancellationToken = default);
    Task<ExportResult> ExportTextAsync(string json, string outputPath, CancellationToken cancellationToken = default);
}
