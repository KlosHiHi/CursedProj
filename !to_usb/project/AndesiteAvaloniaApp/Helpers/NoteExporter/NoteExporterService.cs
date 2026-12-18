using AndesiteAvaloniaApp.Helpers.NoteExporter;
using QuestPDF.Infrastructure;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace AndesiteAvaloniaApp.Helpers.NoteExporter;

public sealed class NoteExporterService : INoteExporter
{
    private readonly NoteExporterOptions _options;

    public NoteExporterService(NoteExporterOptions? options = null)
    {
        _options = options ?? new NoteExporterOptions();
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public Task<ExportResult> ExportWordAsync(string json, string outputPath, CancellationToken cancellationToken = default) =>
        ExecuteAsync(json, outputPath, (doc, path, ct) => WordExporter.WriteAsync(doc, path, _options, ct), cancellationToken);

    public Task<ExportResult> ExportPdfAsync(string json, string outputPath, CancellationToken cancellationToken = default) =>
        ExecuteAsync(json, outputPath, (doc, path, ct) => PdfExporter.WriteAsync(doc, path, _options, ct), cancellationToken);

    public Task<ExportResult> ExportTextAsync(string json, string outputPath, CancellationToken cancellationToken = default) =>
        ExecuteAsync(json, outputPath, TextExporter.WriteAsync, cancellationToken);

    private static async Task<ExportResult> ExecuteAsync(string json, string outputPath,
        Func<ParsedDocument, string, CancellationToken, Task> export, CancellationToken ct)
    {
        var warnings = new List<string>();
        try
        {
            if (string.IsNullOrWhiteSpace(json)) throw new ArgumentException("JSON заметки пуст.", nameof(json));
            if (string.IsNullOrWhiteSpace(outputPath)) throw new ArgumentException("Не указан путь сохранения.", nameof(outputPath));
            var parsed = DocumentParser.Parse(json);
            await export(parsed, outputPath, ct);
            warnings.AddRange(parsed.Warnings);
            return new ExportResult { Success = true, OutputPath = Path.GetFullPath(outputPath), Warnings = warnings };
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            warnings.Add(ex.Message);
            return new ExportResult { Success = false, OutputPath = null, Warnings = warnings };
        }
    }
}
