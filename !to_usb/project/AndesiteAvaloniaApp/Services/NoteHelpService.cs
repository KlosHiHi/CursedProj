using AndesiteAvaloniaApp.ViewModels;
using OxideClassLibrary.DTOs;
using System;
using System.Collections.Generic;

namespace AndesiteAvaloniaApp.Services
{
    public interface INoteHelpService
    {
        string? NoteTitleFilterName { get; set; }
        List<Guid>? SelectedCategories { get; set; }
        List<PresentCategory>? UserCategories { get; set; }

        event Action? OnNoteFilter;
        void FilterNotes();
    }

    public class NoteHelpService : INoteHelpService
    {
        public string? NoteTitleFilterName { get; set; }
        public List<Guid>? SelectedCategories { get; set; }
        public List<PresentCategory>? UserCategories { get; set; }

        public event Action? OnNoteFilter;

        public void FilterNotes()
        {
            OnNoteFilter?.Invoke();
        }
    }
}
