using AndesiteAvaloniaApp.Options;
using AndesiteAvaloniaApp.Services;
using Avalonia.Controls;
using Avalonia.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OxideClassLibrary.DTOs;
using OxideClassLibrary.Extensions;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net.Http.Json;
using System.Threading.Tasks;

namespace AndesiteAvaloniaApp.ViewModels
{    
    public class PresentNote
    {
        public Guid NoteId { get; set; }
        public string Title { get; set; } = null!;
        public string VisibleContent { get; set; } = null!;
        public string JsonContent { get; set; } = null!;
        public Guid? CategoryId { get; set; }
        public bool IsMerge { get; set; }
    }

    public partial class NoteListViewModel(INoteNavigationService service) : ViewModelBase
    {
        private readonly INoteNavigationService _noteNavigationService = service;

        [ObservableProperty]
        private List<PresentNote> _notes = [];

        [ObservableProperty]
        private bool _isAdd = false;

        [ObservableProperty]
        private string _newNoteTitle = "";

        [RelayCommand]
        private async Task StartAddNote()
        {
            IsAdd = !IsAdd;

        }

        [RelayCommand]
        private async Task StopAddNote()
        {
            IsAdd = !IsAdd;
            NewNoteTitle = "";
        }

        [RelayCommand]
        private async Task AddNewNote()
        {
            
        }

        [RelayCommand]
        private async Task LoadUserNotesAsync()
        {
            var userId = TokenStorage.Instance.GetUserId();
            string url = $"Notes/Active/userid={userId}";

            try
            {
                var response = await HttpClientOption.Client.GetFromJsonAsync<List<NoteDto>>(url)
                    ?? throw new NotImplementedException();

                var result = FormatData(response);

                Notes = result;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[{ex.GetType()}] - {ex.Message}, {ex.Data}");
            }
        }

        private List<PresentNote> FormatData(List<NoteDto> notesDto)
        {
            var presentNotes = notesDto.ToDtos();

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
