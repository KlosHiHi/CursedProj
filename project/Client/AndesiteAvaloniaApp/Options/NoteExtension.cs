using AndesiteAvaloniaApp.ViewModels;
using OxideClassLibrary.DTOs;
using System;
using System.Collections.Generic;
using System.Linq;

namespace OxideClassLibrary.Extensions
{
    public static class NoteExtension
    {
        private static string AnalyzeContent(string jsonContent)
        {
            string content = jsonContent;
            return content;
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
                    Content = AnalyzeContent(note.Content),
                    CategoryId = note.CategoryId,
                    IsMerge = DefineMerge(note.NoteId, note.LastChangeTime),
                };
        }

        extension(IEnumerable<NoteDto> notes)
        {
            public IEnumerable<PresentNote?> ToDtos()
                => notes.Select(ToDto);
        }
    }
}
