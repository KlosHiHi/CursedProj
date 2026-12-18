using AndesiteAvaloniaApp.Helpers;
using AndesiteAvaloniaApp.Helpers.NoteExporter;
using AndesiteAvaloniaApp.Options;
using AndesiteAvaloniaApp.Services;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.AspNetCore.Http;
using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace AndesiteAvaloniaApp.ViewModels
{
    public partial class PresentNote(INoteNavigationService navigationService, INoteExporter exportService, ILocalDbService localDbService) : ViewModelBase
    {
        private readonly INoteNavigationService _noteNavigationService = navigationService;
        private readonly INoteExporter _exportService = exportService;
        private readonly ILocalDbService _localDbService = localDbService;

        public Guid NoteId { get; set; }
        public string Title { get; set; } = null!;
        public string VisibleContent { get; set; } = null!;
        public string JsonContent { get; set; } = null!;
        public PresentCategory? Category { get; set; }
        public Guid? CategoryId { get; set; }
        public string Role { get; set; } = null!;
        public bool IsViewer { get; set; }
        public bool IsCommented { get; set; }
        public bool IsCategory { get; set; }

        [ObservableProperty]
        public bool _isMerge;
        public DateTime LastChangeTime { get; set; }
        public DateTime CreationTime { get; set; }

        [ObservableProperty]
        private bool _isConflictResolved;

        private async Task GetCategory()
        {
            var categoryId = CategoryId?.ToString();

            if (categoryId is null)
                return;

            var localCategory = await _localDbService.GetCategoryByIdAsync(categoryId);

            if (localCategory is null)
            {
                await MessageBoxService.ShowSimpleMessageBox("Категория не определена", MsgBoxType.Error);
                return;
            }

            Category = localCategory.ToPresent();
        }

        [RelayCommand]
        private async Task DefineMerge()
        {
            if (IsViewer)
            {
                IsMerge = false;
                return;
            }

            var localNote = await _localDbService.GetNoteByIdAsync(NoteId.ToString());

            if (localNote is null)
            {
                await MessageBoxService.ShowSimpleMessageBox("Локальная запись не определена", MsgBoxType.Error);
                return;
            }

            var localChangeTime = DateTime.Parse(localNote.LastChangeTime);

            if (localChangeTime > LastChangeTime)
                IsMerge = true;

            await GetCategory();
        }

        [RelayCommand]
        private async Task ChangeConflictState()
        {
            IsConflictResolved = !IsConflictResolved;
        }

        [RelayCommand]
        private async Task RejectMerge() // Загружаем серверную версию
        {
            await _localDbService.UpdateNoteTitleAsync(NoteId, Title);
            await _localDbService.UpdateNoteContentAsync(NoteId, JsonContent);

            IsMerge = false;
            IsConflictResolved = !IsConflictResolved;
        }

        [RelayCommand]
        private async Task AccpetMerge() // Оставляем локальную версию
        {
            var note = await _localDbService.GetNoteByIdAsync(NoteId.ToString());

            if (note is null)
                return;

            string urlTitle = $"Notes/Title/noteid={NoteId}";
            string urlContent = $"Notes/Content/noteid={NoteId}";

            string jsonString = JsonHelper.NormalizeJson(note.Content);
            var jsonContent = new StringContent(note.Content, Encoding.UTF8, "application/json");

            try
            {
                var responceTitle = await HttpClientOption.Client.PutAsJsonAsync(urlTitle, Title);
                var responceContent = await HttpClientOption.Client.PutAsync(urlContent, jsonContent);

                responceTitle.EnsureSuccessStatusCode();
                responceContent.EnsureSuccessStatusCode();
                IsMerge = false;
                IsConflictResolved = !IsConflictResolved;
                JsonContent = JsonSerializer.Deserialize<string>(note.Content);
                VisibleContent = "Обновлён!";
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[{ex.GetType()}] - {ex.Message}, {ex.Data}");
            }
        }


        private static TopLevel? GetMainTopLevel()
        {
            if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                return TopLevel.GetTopLevel(desktop.MainWindow);
            }

            if (Application.Current?.ApplicationLifetime is ISingleViewApplicationLifetime singleView)
            {
                return TopLevel.GetTopLevel(singleView.MainView);
            }

            return null;
        }

        [RelayCommand]
        private async Task ExportNote()
        {
            var content = JsonContent;

            var topLevel = TopLevel.GetTopLevel(GetMainTopLevel())
                ?? throw new InvalidOperationException();

            var file = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Экспорт заметки",
                SuggestedFileName = "Note",
                DefaultExtension = "docx",
                FileTypeChoices =
                [
                    new FilePickerFileType("Документ Word")
                    {
                        Patterns = ["*.docx"]
                    },
                    new FilePickerFileType("Pdf Документ")
                    {
                        Patterns = ["*.pdf"]
                    },
                    new FilePickerFileType("Текстовый Документ")
                    {
                        Patterns = ["*.txt"]
                    },
                ]
            });

            if (file is null)
                return;

            var path = file.Path.LocalPath;

            var extension = Path.GetExtension(path).ToLowerInvariant();
            try
            {
                var result = extension switch
                {
                    ".docx" => await _exportService.ExportWordAsync(content, path),
                    ".pdf" => await _exportService.ExportPdfAsync(content, path),
                    ".txt" => await _exportService.ExportTextAsync(content, path),
                    _ => throw new NotSupportedException()
                };
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[{ex.GetType()}] - {ex.Message}, {ex.Data}");
            }
        }

        [RelayCommand]
        private async Task DeleteNote()
        {
            string url = $"Notes/noteid={NoteId}";

            try
            {
                var response = await HttpClientOption.Client.DeleteAsync(url)
                     ?? throw new BadHttpRequestException("Не сработало", 418);

                response.EnsureSuccessStatusCode();

                await _noteNavigationService.CloseEditorPage();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[{ex.GetType()}] - {ex.Message}, {ex.Data}");
            }
        }

        [RelayCommand]
        private async Task ChangeNoteState(string stateType)
        {
            string type = stateType;
            string url = $"Notes/{stateType}/noteid={NoteId}";

            try
            {
                var response = await HttpClientOption.Client.DeleteAsync(url)
                     ?? throw new BadHttpRequestException("Не сработало", 418);

                response.EnsureSuccessStatusCode();

                switch (response.StatusCode)
                {
                    case HttpStatusCode.NoContent:
                        await MessageBoxService.ShowSimpleMessageBox("Состояние записи успешно изменено", MsgBoxType.Success);
                        break;
                    case HttpStatusCode.BadRequest:
                        await MessageBoxService.ShowSimpleMessageBox("При обработке произошла ошибка", MsgBoxType.Error, "Ошибка запроса");
                        break;
                    case HttpStatusCode.NotFound:
                        await MessageBoxService.ShowSimpleMessageBox("При обработке произошла ошибка", MsgBoxType.Error, "Не найден");
                        break;
                }

                await _noteNavigationService.CloseEditorPage();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[{ex.GetType()}] - {ex.Message}, {ex.Data}");
            }
        }
    }
}
