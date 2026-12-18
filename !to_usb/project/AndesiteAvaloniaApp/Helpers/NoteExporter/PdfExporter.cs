using AndesiteAvaloniaApp.Helpers.NoteExporter;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace AndesiteAvaloniaApp.Helpers.NoteExporter;

internal static class PdfExporter
{
    public static async Task WriteAsync(ParsedDocument parsed, string path, NoteExporterOptions options, CancellationToken ct)
    {
        var preparedBlocks = new List<(DocBlock Block, PreparedImage? Image)>();
        foreach (var block in parsed.Blocks)
        {
            ct.ThrowIfCancellationRequested();
            if (block is ImageBlock image)
            {
                try { preparedBlocks.Add((block, await ImageProcessor.LoadAsPngAsync(image.Source, ct))); }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    parsed.Warnings.Add($"Не удалось добавить изображение '{image.Source}': {ex.Message}");
                    preparedBlocks.Add((block, null));
                }
            }
            else preparedBlocks.Add((block, null));
        }

        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        var pageSize = options.PageSize.Equals("Letter", StringComparison.OrdinalIgnoreCase) ? PageSizes.Letter : PageSizes.A4;
        Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(pageSize);
                page.Margin(options.PageMarginPoints);
                page.DefaultTextStyle(x => x.FontFamily(options.FontFamily).FontSize(options.BodyFontSize));
                page.Content().Column(column =>
                {
                    column.Spacing(4);
                    foreach (var entry in preparedBlocks)
                    {
                        ct.ThrowIfCancellationRequested();
                        switch (entry.Block)
                        {
                            case ParagraphBlock paragraph:
                                column.Item().Element(c => ComposeParagraph(c, paragraph, options));
                                break;
                            case ImageBlock image when entry.Image is not null:
                                var size = ImageProcessor.GetPdfSize(entry.Image, image.Width, options.MaxImageWidthPoints);
                                column.Item().PaddingVertical(4).Width(size.Width).Image(entry.Image.Bytes).FitWidth();
                                break;
                            case ImageBlock:
                                if (!string.IsNullOrWhiteSpace(options.MissingImageText))
                                    column.Item().Text(options.MissingImageText).FontColor(Colors.Grey.Darken1).Italic();
                                break;
                        }
                    }
                });
                page.Footer().AlignCenter().Text(x => x.CurrentPageNumber().FontSize(9).FontColor(Colors.Grey.Darken1));
            });
        }).GeneratePdf(path);
    }

    private static void ComposeParagraph(IContainer container, ParagraphBlock paragraph, NoteExporterOptions options)
    {
        var fontSize = paragraph.HeadingLevel switch
        {
            1 => options.Heading1FontSize,
            2 => options.Heading2FontSize,
            3 => options.Heading3FontSize,
            _ => options.BodyFontSize
        };
        var indent = paragraph.ListDepth * 18f;
        if (paragraph.ListPrefix is not null) indent += 18;
        container.PaddingLeft(indent).PaddingBottom(paragraph.HeadingLevel > 0 ? 8 : 3).Text(text =>
        {
            text.DefaultTextStyle(s => s.FontFamily(options.FontFamily).FontSize(fontSize));
            if (paragraph.ListPrefix is not null)
            {
                var prefix = text.Span(paragraph.ListPrefix + " ");
                prefix.Bold();
            }
            foreach (var run in paragraph.Runs)
            {
                var span = text.Span(run.Text);
                if (run.Bold || paragraph.HeadingLevel > 0) span.Bold();
                if (run.Italic) span.Italic();
                if (run.Underline) span.Underline();
                if (run.Strike) span.Strikethrough();
                if (!string.IsNullOrWhiteSpace(run.Color)) span.FontColor(QuestPDF.Infrastructure.Color.FromHex("#" + run.Color));
            }
            if (paragraph.Runs.Count == 0 && paragraph.ListPrefix is null) text.Span(" ");
        });
    }
}
