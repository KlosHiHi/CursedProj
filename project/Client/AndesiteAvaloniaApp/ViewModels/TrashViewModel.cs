using AndesiteAvaloniaApp.Options;
using AndesiteAvaloniaApp.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OxideClassLibrary.DTOs;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net.Http.Json;
using System.Text;
using System.Threading.Tasks;

namespace AndesiteAvaloniaApp.ViewModels
{
    public partial class TrashViewModel(ILocalDbService localDbService) : ViewModelBase
    {
        private readonly ILocalDbService _localDbService = localDbService;

        [ObservableProperty]
        private List<PresentNote> _trashNotes = [];

        [ObservableProperty]
        private List<PresentNote> _filteredNotes = [];

        [ObservableProperty]
        private bool _isListEmpty = false;

        [ObservableProperty]
        private string _searchText = "";

        private async void LoadUpdateNotesAsync()
        {
            var userId = TokenStorage.Instance.GetUserId();
            string url = $"Notes/Trash/userid={userId}";

            try
            {
                var response = await HttpClientOption.Client.GetFromJsonAsync<List<NoteDto>>(url)
                    ?? throw new NotImplementedException();

                await _localDbService.SyncNotesAsync(response, "deleted");
                var result = FormatData(response);
                TrashNotes = result;
                FilteredNotes = TrashNotes;

                IsListEmpty = TrashNotes.Count == 0;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[{ex.GetType()}] - {ex.Message}, {ex.Data}");
            }
        }

        [RelayCommand]
        private async Task FilterNotesAsync()
        {
            var filtered = new List<PresentNote>();

            if (String.IsNullOrEmpty(SearchText))
                filtered = TrashNotes;
            else
                filtered = [.. TrashNotes.Where(n => n.Title.Contains(SearchText, StringComparison.CurrentCultureIgnoreCase))];

            FilteredNotes = filtered;
            IsListEmpty = FilteredNotes.Count == 0;
        }

        [RelayCommand]
        private async Task LoadTrashNotesAsync()
        {
            LoadUpdateNotesAsync();
        }

        private static List<PresentNote> FormatData(List<NoteDto> notesDto)
        {
            var presentNotes = notesDto.ToDtos();
            var notes = new List<PresentNote>();
            foreach (var note in presentNotes)
            {
                note.IsViewer = true;
                notes.Add(note);
            }
            return presentNotes.ToList()!;
        }
    }
}
