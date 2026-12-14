using AndesiteAvaloniaApp.Models;
using AndesiteAvaloniaApp.Options;
using AndesiteAvaloniaApp.Services;
using Avalonia.Controls;
using Avalonia.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OxideClassLibrary.DTOs;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace AndesiteAvaloniaApp.ViewModels
{
    public partial class LocalNoteListViewModel : ViewModelBase
    {
        private readonly ILocalNoteNavigationService _noteNavigationService;
        private readonly INoteHelpService _noteHelpService;
        private readonly ILocalDbService _localDbService;

        [ObservableProperty]
        private List<PresentNote> _notes = [];

        [ObservableProperty]
        private List<PresentNote> _filteredNotes = [];

        [ObservableProperty]
        private List<PresentCategory> _userCategories = [];

        [ObservableProperty]
        private PresentCategory? _newNoteCategory = null;

        [ObservableProperty]
        private bool _isListEmpty = false;

        [ObservableProperty]
        private bool _isAdd = false;

        [ObservableProperty]
        private string _newNoteTitle = "";

        public LocalNoteListViewModel(ILocalNoteNavigationService navigationService, INoteHelpService helpService, ILocalDbService localDbService)
        {
            _noteNavigationService = navigationService;
            _noteHelpService = helpService;
            _localDbService = localDbService;

            UserCategories = _noteHelpService.UserCategories ?? [];

            _noteHelpService.OnNoteFilter += _noteHelpService_OnNoteFilter;
        }

        private void _noteHelpService_OnNoteFilter()
        {
            FilterCategory();
        }

        private void FilterCategory()
        {
            var selectedCatIds = _noteHelpService.SelectedCategories;
            var title = _noteHelpService.NoteTitleFilterName;
            var filtered = new List<PresentNote>();

            if (String.IsNullOrEmpty(title))
                filtered = Notes;
            else
                filtered = [.. Notes.Where(n => n.Title.Contains(title, StringComparison.CurrentCultureIgnoreCase))];

            if (selectedCatIds is null || selectedCatIds.Count == 0)
                FilteredNotes = filtered;
            else
                FilteredNotes = [.. filtered.Where(n => n.CategoryId is not null && selectedCatIds.Contains((Guid)n.CategoryId))];

            IsListEmpty = FilteredNotes.Count == 0;
        }

        [RelayCommand]
        private async Task StartAddNote()
        {
            IsAdd = !IsAdd;
        }

        [RelayCommand]
        private void StopAddNote()
        {
            IsAdd = !IsAdd;
            NewNoteTitle = "";
        }

        [RelayCommand]
        private async Task AddNewNote()
        {
            if (String.IsNullOrWhiteSpace(NewNoteTitle))
                return;

            var categoryId = NewNoteCategory?.CategoryId;

            var note = new NoteDto()
            {
                NoteId = Guid.NewGuid(),
                Title = NewNoteTitle,
                Content = "{}",
                CategoryId = categoryId,
                CreationTime = DateTime.UtcNow,
                LastChangeTime = DateTime.UtcNow,
                IsCommented = false,
            };

            await _localDbService.AddAsync(note);
            StopAddNote();
        }


        [RelayCommand]
        private async Task LoadUserNotesAsync()
        {
            try
            {
                var notes = await _localDbService.GetAllNotesAsync();
                var result = FormatData(notes);
                Notes = result;
                FilteredNotes = Notes;
                IsListEmpty = FilteredNotes.Count == 0;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[{ex.GetType()}] - {ex.Message}, {ex.Data}");
            }
        }

        private static List<PresentNote> FormatData(List<Models.Note> notesDto)
        {
            var presentNotes = notesDto.ToPresents();
            return presentNotes.ToList()!;
        }

        [RelayCommand]
        private void OpenNote(object? args)
        {
            try
            {
                if (args is TappedEventArgs e)
                {
                    if (e.Source is Border border)
                    {
                        var selectNote = border.DataContext as PresentNote;

                        var note = new NoteDto()
                        {
                            NoteId = selectNote!.NoteId,
                            Title = selectNote.Title,
                            Content = selectNote.JsonContent,
                        };

                        _noteNavigationService.OpenEditorPage(note);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[{ex.GetType()}] - {ex.Message}, {ex.Data}");
            }
        }
    }
}
