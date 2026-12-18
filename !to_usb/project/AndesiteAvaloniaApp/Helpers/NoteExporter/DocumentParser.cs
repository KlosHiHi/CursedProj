using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace AndesiteAvaloniaApp.Helpers.NoteExporter;

internal sealed record TextRun(string Text, bool Bold = false, bool Italic = false,
    bool Underline = false, bool Strike = false, string? Color = null);

internal abstract record DocBlock;
internal sealed record ParagraphBlock(List<TextRun> Runs, int HeadingLevel = 0, int ListDepth = 0, string? ListPrefix = null) : DocBlock;
internal sealed record ImageBlock(string Source, int? Width, int? Height) : DocBlock;

internal sealed class ParsedDocument
{
    public List<DocBlock> Blocks { get; } = [];
    public List<string> Warnings { get; } = [];
}

internal static class DocumentParser
{
    public static ParsedDocument Parse(string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object || !GetString(root, "type").Equals("doc", StringComparison.Ordinal))
            throw new FormatException("Ожидался Tiptap JSON-документ с type = 'doc'.");

        var result = new ParsedDocument();
        if (root.TryGetProperty("content", out var content))
            ParseChildren(content, result, 0);
        return result;
    }

    private static void ParseChildren(JsonElement children, ParsedDocument doc, int depth)
    {
        if (children.ValueKind != JsonValueKind.Array) return;
        foreach (var node in children.EnumerateArray()) ParseNode(node, doc, depth);
    }

    private static void ParseNode(JsonElement node, ParsedDocument doc, int depth)
    {
        var type = GetString(node, "type");
        switch (type)
        {
            case "paragraph":
                doc.Blocks.Add(new ParagraphBlock(ReadInlineContent(node)));
                break;
            case "heading":
                var level = 1;
                if (node.TryGetProperty("attrs", out var headingAttrs) && headingAttrs.TryGetProperty("level", out var levelEl) && levelEl.TryGetInt32(out var parsedLevel))
                    level = Math.Clamp(parsedLevel, 1, 3);
                doc.Blocks.Add(new ParagraphBlock(ReadInlineContent(node), level));
                break;
            case "image":
                if (node.TryGetProperty("attrs", out var attrs))
                {
                    var src = GetString(attrs, "src");
                    if (!string.IsNullOrWhiteSpace(src))
                    {
                        int? width = GetNullableInt(attrs, "width");
                        int? height = GetNullableInt(attrs, "height");
                        doc.Blocks.Add(new ImageBlock(src, width, height));
                    }
                }
                break;
            case "orderedList":
            case "bulletList":
                var ordered = type == "orderedList";
                var start = 1;
                if (ordered && node.TryGetProperty("attrs", out var listAttrs) && listAttrs.TryGetProperty("start", out var startEl) && startEl.TryGetInt32(out var startValue)) start = startValue;
                ParseList(node, doc, depth, ordered, start);
                break;
            case "listItem":
                ParseChildren(GetContent(node), doc, depth);
                break;
            case "text":
                // Text nodes are normally handled by paragraph/list inline readers.
                break;
            default:
                // Preserve readable text from unknown container nodes where possible.
                if (node.TryGetProperty("content", out var nested)) ParseChildren(nested, doc, depth);
                break;
        }
    }

    private static void ParseList(JsonElement list, ParsedDocument doc, int depth, bool ordered, int start)
    {
        if (!list.TryGetProperty("content", out var items) || items.ValueKind != JsonValueKind.Array) return;
        var index = start;
        foreach (var item in items.EnumerateArray())
        {
            if (GetString(item, "type") != "listItem") continue;
            var prefix = ordered ? $"{index}." : "•";
            ParseListItem(item, doc, depth, prefix);
            index++;
        }
    }

    private static void ParseListItem(JsonElement item, ParsedDocument doc, int depth, string prefix)
    {
        if (!item.TryGetProperty("content", out var content) || content.ValueKind != JsonValueKind.Array)
        {
            doc.Blocks.Add(new ParagraphBlock([], 0, depth, prefix));
            return;
        }
        var firstParagraphWritten = false;
        foreach (var child in content.EnumerateArray())
        {
            var type = GetString(child, "type");
            if (type == "paragraph" || type == "heading")
            {
                var heading = 0;
                if (type == "heading" && child.TryGetProperty("attrs", out var a) && a.TryGetProperty("level", out var l) && l.TryGetInt32(out var lv)) heading = Math.Clamp(lv, 1, 3);
                doc.Blocks.Add(new ParagraphBlock(ReadInlineContent(child), heading, depth, firstParagraphWritten ? null : prefix));
                firstParagraphWritten = true;
            }
            else if (type == "orderedList" || type == "bulletList")
            {
                var ordered = type == "orderedList";
                var start = 1;
                if (ordered && child.TryGetProperty("attrs", out var a) && a.TryGetProperty("start", out var s) && s.TryGetInt32(out var sv)) start = sv;
                ParseList(child, doc, depth + 1, ordered, start);
            }
            else if (type == "image") ParseNode(child, doc, depth);
            else if (child.TryGetProperty("content", out var nested)) ParseChildren(nested, doc, depth);
        }
        if (!firstParagraphWritten) doc.Blocks.Add(new ParagraphBlock([], 0, depth, prefix));
    }

    private static List<TextRun> ReadInlineContent(JsonElement node)
    {
        var runs = new List<TextRun>();
        if (!node.TryGetProperty("content", out var content) || content.ValueKind != JsonValueKind.Array) return runs;
        foreach (var child in content.EnumerateArray())
        {
            if (GetString(child, "type") != "text") continue;
            var text = GetString(child, "text");
            bool bold = false, italic = false, underline = false, strike = false;
            string? color = null;
            if (child.TryGetProperty("marks", out var marks) && marks.ValueKind == JsonValueKind.Array)
            {
                foreach (var mark in marks.EnumerateArray())
                {
                    switch (GetString(mark, "type"))
                    {
                        case "bold": bold = true; break;
                        case "italic": italic = true; break;
                        case "underline": underline = true; break;
                        case "strike": strike = true; break;
                        case "textStyle":
                            if (mark.TryGetProperty("attrs", out var markAttrs)) color = NormalizeColor(GetString(markAttrs, "color"));
                            break;
                    }
                }
            }
            runs.Add(new TextRun(text, bold, italic, underline, strike, color));
        }
        return runs;
    }

    public static string ResolveImagePath(string source)
    {
        if (Uri.TryCreate(source, UriKind.Absolute, out var uri) && uri.IsFile) return uri.LocalPath;
        if (source.StartsWith("file:", StringComparison.OrdinalIgnoreCase)) return new Uri(source).LocalPath;
        return Path.GetFullPath(source);
    }

    public static string? NormalizeColor(string color)
    {
        if (string.IsNullOrWhiteSpace(color)) return null;
        var hex = Regex.Match(color, "^#(?<hex>[0-9a-fA-F]{6})$");
        if (hex.Success) return hex.Groups["hex"].Value.ToUpperInvariant();
        var rgb = Regex.Match(color, "^rgb\\(\\s*(\\d{1,3})\\s*,\\s*(\\d{1,3})\\s*,\\s*(\\d{1,3})\\s*\\)$", RegexOptions.IgnoreCase);
        if (rgb.Success && int.TryParse(rgb.Groups[1].Value, out var r) && int.TryParse(rgb.Groups[2].Value, out var g) && int.TryParse(rgb.Groups[3].Value, out var b)
            && r <= 255 && g <= 255 && b <= 255) return $"{r:X2}{g:X2}{b:X2}";
        return null;
    }

    private static string GetString(JsonElement element, string property) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() ?? "" : "";
    private static JsonElement GetContent(JsonElement element) => element.TryGetProperty("content", out var content) ? content : default;
    private static int? GetNullableInt(JsonElement element, string property) => element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var number) ? number : null;
}
