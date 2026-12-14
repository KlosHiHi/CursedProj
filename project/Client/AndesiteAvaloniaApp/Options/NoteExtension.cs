using AndesiteAvaloniaApp.ViewModels;
using OxideClassLibrary.DTOs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace AndesiteAvaloniaApp.Options
{
    public static class NoteExtension
    {
        private static void ExtractText(JsonElement element, StringBuilder result)
        {
            if (result.Length >= 500)
            {
                result.Append("...");
                return;
            }

            if (element.ValueKind != JsonValueKind.Object)
                return;

            if (element.TryGetProperty("type", out var type) && type.GetString() == "text")
            {
                if (element.TryGetProperty("text", out var text))
                    result.Append($"{text.GetString()} ");

                return;
            }

            if (element.TryGetProperty("content", out var content) && content.ValueKind == JsonValueKind.Array)
            {
                foreach (var child in content.EnumerateArray())
                {
                    ExtractText(child, result);
                }
            }
        }

        private static string AnalyzeContent(string jsonContent)
        {
            using var document = JsonDocument.Parse(jsonContent);
            var result = new StringBuilder();

            ExtractText(document.RootElement, result);

            return result.ToString().Trim();
        }

        private static bool DefineMerge(Guid noteId, DateTime serverChangeTime)
        {


            return false;
        }

        extension(NoteDto note)
        {
            public PresentNote? ToDto()
                => note is null ? null : new()
                {
                    NoteId = note.NoteId,
                    Title = note.Title,
                    VisibleContent = AnalyzeContent(note.Content),
                    JsonContent = note.Content,
                    CategoryId = note.CategoryId,
                    Role = note.Role,
                    IsMerge = DefineMerge(note.NoteId, note.LastChangeTime),
                };
        }

        extension(IEnumerable<NoteDto> notes)
        {
            public IEnumerable<PresentNote?> ToDtos()
                => notes.Select(ToDto);
        }

        extension(Models.Note note)
        {
            public PresentNote? ToPresent()
                => note is null ? null : new()
                {
                    NoteId = Guid.Parse(note.NoteId),
                    Title = note.Title,
                    VisibleContent = AnalyzeContent(note.Content),
                    JsonContent = note.Content,
                    CategoryId = note.CategoryId is null ? null : Guid.Parse(note.CategoryId),
                    Role = "Владелец",
                    IsMerge = false,
                };
        }

        extension(IEnumerable<Models.Note> notes)
        {
            public IEnumerable<PresentNote?> ToPresents()
                => notes.Select(ToPresent);
        }
    }
}
