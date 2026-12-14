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
using System.Net;
using System.Net.Http.Json;
using System.Threading.Tasks;

namespace AndesiteAvaloniaApp.ViewModels
{
    public partial class PresentNote : ViewModelBase
    {
        public Guid NoteId { get; set; }
        public string Title { get; set; } = null!;
        public string VisibleContent { get; set; } = null!;
        public string JsonContent { get; set; } = null!;
        public Guid? CategoryId { get; set; }
        public string Role { get; set; } = null!;
        public bool IsMerge { get; set; }


        [RelayCommand]
        private async Task ChangeNoteState(string stateType)
        {
            string url = $"Notes/{stateType}/noteid={NoteId}​";

            try
            {
                var response = await HttpClientOption.Client.DeleteAsync(url)
                    ?? throw new NotImplementedException();

                response.EnsureSuccessStatusCode();

                switch (response.StatusCode)
                {
                    case HttpStatusCode.OK:
                        await MessageBoxService.ShowSimpleMessageBox("Состояние записи успешно изменено", MsgBoxType.Success);
                        break;
                    case HttpStatusCode.BadRequest:
                        await MessageBoxService.ShowSimpleMessageBox("При добавлении произошла ошибка", MsgBoxType.Error, "Ошибка запроса");
                        break;
                    case HttpStatusCode.NotFound:
                        await MessageBoxService.ShowSimpleMessageBox("При добавлении произошла ошибка", MsgBoxType.Error, "Не найден");
                        break;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[{ex.GetType()}] - {ex.Message}, {ex.Data}");
            }
        }
    }

    public partial class NoteListViewModel : ViewModelBase
    {
        private readonly INoteNavigationService _noteNavigationService;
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

        public NoteListViewModel(INoteNavigationService navigationService, INoteHelpService helpService, ILocalDbService localDbService)
        {
            _noteNavigationService = navigationService;
            _noteNavigationService.OnCloseEditor += LoadUpdateNotesAsync;
            _noteHelpService = helpService;
            _localDbService = localDbService;

            UserCategories = _noteHelpService.UserCategories ?? [];

            _noteHelpService.OnNoteFilter += _noteHelpService_OnNoteFilter;
        }

        private void _noteHelpService_OnNoteFilter()
        {
            FilterNotes();
        }

        private void FilterNotes()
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
        private async Task StopAddNote()
        {
            IsAdd = !IsAdd;
            NewNoteTitle = "";
        }

        [RelayCommand]
        private async Task AddNewNote()
        {
            if (String.IsNullOrWhiteSpace(NewNoteTitle))
                return;

            var note = await PostNoteAsync();

            if (note is null)
            {
                await MessageBoxService.ShowSimpleMessageBox("При добавлении произошла ошибка", MsgBoxType.Error, "Ошибка запроса");
                return;
            }

            await _localDbService.AddAsync(note);
        }

        private async Task<NoteDto?> PostNoteAsync()
        {
            string url = $"Notes";
            var userId = TokenStorage.Instance.GetUserId();
            var categoryId = NewNoteCategory?.CategoryId;

            var newNote = new NewNote
            {
                UserId = Guid.Parse(userId!),
                Title = NewNoteTitle,
                CategoryId = categoryId,
            };

            try
            {
                var response = await HttpClientOption.Client.PostAsJsonAsync(url, newNote)
                    ?? throw new NotImplementedException();

                response.EnsureSuccessStatusCode();

                switch (response.StatusCode)
                {
                    case HttpStatusCode.Created:
                        return await response.Content.ReadFromJsonAsync<NoteDto>();
                    case HttpStatusCode.BadRequest:
                        await MessageBoxService.ShowSimpleMessageBox("При добавлении произошла ошибка", MsgBoxType.Error, "Ошибка запроса");
                        break;
                    case HttpStatusCode.NotFound:
                        await MessageBoxService.ShowSimpleMessageBox("При добавлении произошла ошибка", MsgBoxType.Error, "Не найден");
                        break;
                }
                return null;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[{ex.GetType()}] - {ex.Message}, {ex.Data}");
                return null;
            }
        }

        private async void LoadUpdateNotesAsync()
        {
            var userId = TokenStorage.Instance.GetUserId();
            string url = $"Notes/Active/userid={userId}";

            try
            {
                var response = await HttpClientOption.Client.GetFromJsonAsync<List<NoteDto>>(url)
                    ?? throw new NotImplementedException();

                await _localDbService.SyncNotesAsync(response, "active");
                var result = FormatData(response);
                Notes = result;
                FilteredNotes = Notes;
                IsListEmpty = FilteredNotes.Count == 0;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[{ex.GetType()}] - {ex.Message}, {ex.Data}");
            }
        }

        [RelayCommand]
        private async Task LoadUserNotesAsync()
        {
            LoadUpdateNotesAsync();
        }

        private static List<PresentNote> FormatData(List<NoteDto> notesDto)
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
                            Role = selectNote.Role,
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
