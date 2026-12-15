using AndesiteAvaloniaApp.Helpers;
using AndesiteAvaloniaApp.Helpers.NoteExporter;
using AndesiteAvaloniaApp.Services;
using AndesiteAvaloniaApp.ViewModels;
using Microsoft.Extensions.DependencyInjection;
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

        extension(NoteDto note)
        {
            public PresentNote? ToDto()
                => note is null ? null : new(ServiceLocator.ServiceProvider.GetRequiredService<INoteNavigationService>(), 
                    ServiceLocator.ServiceProvider.GetRequiredService<INoteExporter>(),
                    ServiceLocator.ServiceProvider.GetRequiredService<ILocalDbService>())
                {
                    NoteId = note.NoteId,
                    Title = note.Title,
                    VisibleContent = AnalyzeContent(note.Content),
                    JsonContent = note.Content,
                    CategoryId = note.CategoryId,
                    Role = note.Role,
                    IsMerge = false,
                    CreationTime = note.CreationTime,
                    LastChangeTime = note.LastChangeTime,
                    IsCommented = note.IsCommented,
                    IsViewer = note.Role == "Зритель",
                    Category = null,
                };

            public LocalPresentNote? ToLocal()
                => note is null ? null : new(
                    ServiceLocator.ServiceProvider.GetRequiredService<INoteExporter>(),
                    ServiceLocator.ServiceProvider.GetRequiredService<ILocalDbService>())
                {
                    NoteId = note.NoteId,
                    Title = note.Title,
                    VisibleContent = AnalyzeContent(note.Content),
                    JsonContent = note.Content,
                    CategoryId = note.CategoryId,
                    Role = note.Role,
                    CreationTime = note.CreationTime,
                    LastChangeTime = note.LastChangeTime,
                    IsCommented = note.IsCommented,
                    IsViewer = note.Role == "Зритель",
                    Category = null,
                };
        }

        extension(IEnumerable<NoteDto> notes)
        {
            public IEnumerable<PresentNote?> ToDtos()
                => notes.Select(ToDto);


            public IEnumerable<LocalPresentNote?> ToLocals()
                => notes.Select(ToLocal);
        }

        extension(Models.Note note)
        {
            public LocalPresentNote? ToPresent()
                => note is null ? null : new( 
                    ServiceLocator.ServiceProvider.GetRequiredService<INoteExporter>(),
                    ServiceLocator.ServiceProvider.GetRequiredService<ILocalDbService>())
                {
                    NoteId = Guid.Parse(note.NoteId),
                    Title = note.Title,
                    VisibleContent = AnalyzeContent(JsonHelper.NormalizeJson(note.Content)),
                    JsonContent = note.Content,
                    CategoryId = note.CategoryId is null ? null : Guid.Parse(note.CategoryId),
                    Role = "Владелец",
                };
        }

        extension(IEnumerable<Models.Note> notes)
        {
            public IEnumerable<LocalPresentNote?> ToPresents()
                => notes.Select(ToPresent);
        }
    }
}
