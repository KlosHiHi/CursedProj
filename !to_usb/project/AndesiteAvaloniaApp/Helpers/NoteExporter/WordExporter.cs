using AndesiteAvaloniaApp.Helpers.NoteExporter;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using A = DocumentFormat.OpenXml.Drawing;
using DW = DocumentFormat.OpenXml.Drawing.Wordprocessing;
using PIC = DocumentFormat.OpenXml.Drawing.Pictures;

namespace AndesiteAvaloniaApp.Helpers.NoteExporter;

internal static class WordExporter
{
    public static async Task WriteAsync(ParsedDocument parsed, string path, NoteExporterOptions options, CancellationToken ct)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        using var word = WordprocessingDocument.Create(path, WordprocessingDocumentType.Document);
        var main = word.AddMainDocumentPart();
        main.Document = new Document(new Body());
        var body = main.Document.Body!;

        uint drawingId = 1;
        foreach (var block in parsed.Blocks)
        {
            ct.ThrowIfCancellationRequested();
            switch (block)
            {
                case ParagraphBlock p:
                    body.Append(CreateParagraph(p, options));
                    break;
                case ImageBlock image:
                    try
                    {
                        var prepared = await ImageProcessor.LoadAsPngAsync(image.Source, ct);
                        var part = main.AddImagePart(ImagePartType.Png);
                        using (var stream = new MemoryStream(prepared.Bytes)) part.FeedData(stream);
                        var relationshipId = main.GetIdOfPart(part);
                        var (cx, cy) = ImageProcessor.GetDocxSize(prepared, image.Width, options.MaxImageWidthPoints);
                        body.Append(new Paragraph(new Run(CreateDrawing(relationshipId, cx, cy, drawingId++))));
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        parsed.Warnings.Add($"Не удалось добавить изображение '{image.Source}': {ex.Message}");
                        if (!string.IsNullOrWhiteSpace(options.MissingImageText)) body.Append(new Paragraph(new Run(new Text(options.MissingImageText) { Space = SpaceProcessingModeValues.Preserve })));
                    }
                    break;
            }
        }
        body.Append(new SectionProperties(new PageSize { Width = 11906, Height = 16838 },
            new PageMargin { Top = 850, Right = 850, Bottom = 850, Left = 850, Header = 425, Footer = 425, Gutter = 0 }));
        main.Document.Save();
    }

    private static Paragraph CreateParagraph(ParagraphBlock block, NoteExporterOptions options)
    {
        var paragraph = new Paragraph();
        var pPr = new ParagraphProperties();
        if (block.ListDepth > 0 || block.ListPrefix is not null)
        {
            pPr.Append(new Indentation { Left = (block.ListDepth * 360 + 360).ToString(), Hanging = "240" });
        }
        if (block.HeadingLevel > 0)
        {
            pPr.Append(new SpacingBetweenLines { Before = "240", After = "120" });
        }
        else pPr.Append(new SpacingBetweenLines { After = "100" });
        paragraph.Append(pPr);

        if (block.ListPrefix is not null)
            paragraph.Append(CreateRun(new Text(block.ListPrefix + " "), false, false, false, false, null, options, 0));
        foreach (var item in block.Runs)
            paragraph.Append(CreateRun(new Text(item.Text) { Space = SpaceProcessingModeValues.Preserve }, item.Bold, item.Italic, item.Underline, item.Strike, item.Color, options, block.HeadingLevel));
        if (block.Runs.Count == 0 && block.ListPrefix is null) paragraph.Append(new Run(new Text("")));
        return paragraph;
    }

    private static Run CreateRun(Text text, bool bold, bool italic, bool underline, bool strike, string? color, NoteExporterOptions options, int heading)
    {
        var props = new RunProperties();
        var size = heading switch { 1 => options.Heading1FontSize, 2 => options.Heading2FontSize, 3 => options.Heading3FontSize, _ => options.BodyFontSize };
        props.Append(new RunFonts { Ascii = options.FontFamily, HighAnsi = options.FontFamily, ComplexScript = options.FontFamily });
        props.Append(new FontSize { Val = ((int)Math.Round(size * 2)).ToString() });
        if (bold || heading > 0) props.Append(new Bold());
        if (italic) props.Append(new Italic());
        if (underline) props.Append(new Underline { Val = UnderlineValues.Single });
        if (strike) props.Append(new Strike());
        if (!string.IsNullOrWhiteSpace(color)) props.Append(new Color { Val = color });
        return new Run(props, text);
    }

    private static DW.Inline CreateDrawing(string relationshipId, long cx, long cy, uint drawingId)
    {
        return new DW.Inline(
            new DW.Extent { Cx = cx, Cy = cy },
            new DW.EffectExtent { LeftEdge = 0L, TopEdge = 0L, RightEdge = 0L, BottomEdge = 0L },
            new DW.DocProperties { Id = drawingId, Name = $"Note image {drawingId}" },
            new DW.NonVisualGraphicFrameDrawingProperties(new A.GraphicFrameLocks { NoChangeAspect = true }),
            new A.Graphic(new A.GraphicData(
                new PIC.Picture(
                    new PIC.NonVisualPictureProperties(
                        new PIC.NonVisualDrawingProperties { Id = drawingId, Name = $"image-{drawingId}.png" },
                        new PIC.NonVisualPictureDrawingProperties()),
                    new PIC.BlipFill(new A.Blip { Embed = relationshipId }, new A.Stretch(new A.FillRectangle())),
                    new PIC.ShapeProperties(
                        new A.Transform2D(new A.Offset { X = 0L, Y = 0L }, new A.Extents { Cx = cx, Cy = cy }),
                        new A.PresetGeometry(new A.AdjustValueList()) { Preset = A.ShapeTypeValues.Rectangle })))
            { Uri = "http://schemas.openxmlformats.org/drawingml/2006/picture" }))
        { DistanceFromTop = 0U, DistanceFromBottom = 0U, DistanceFromLeft = 0U, DistanceFromRight = 0U };
    }
}
