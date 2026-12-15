using AndesiteAvaloniaApp.Helpers.NoteExporter;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace AndesiteAvaloniaApp.Helpers.NoteExporter;

internal static class TextExporter
{
    public static async Task WriteAsync(ParsedDocument document, string outputPath, CancellationToken cancellationToken)
    {
        var builder = new StringBuilder();
        foreach (var block in document.Blocks)
        {
            cancellationToken.ThrowIfCancellationRequested();
            switch (block)
            {
                case ParagraphBlock paragraph:
                    var text = string.Concat(paragraph.Runs.Select(r => r.Text));
                    if (paragraph.ListPrefix is not null)
                        builder.Append(' ', paragraph.ListDepth * 2).Append(paragraph.ListPrefix).Append(' ');
                    builder.AppendLine(text);
                    break;
                case ImageBlock image:
                    string path;
                    try { path = DocumentParser.ResolveImagePath(image.Source); }
                    catch { path = image.Source; }
                    builder.AppendLine(path);
                    break;
            }
        }
        var directory = Path.GetDirectoryName(Path.GetFullPath(outputPath));
        if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
        await File.WriteAllTextAsync(outputPath, builder.ToString(), new UTF8Encoding(true), cancellationToken);
    }
}
