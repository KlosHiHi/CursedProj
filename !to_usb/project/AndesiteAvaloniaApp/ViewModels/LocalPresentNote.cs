using AndesiteAvaloniaApp.Helpers.NoteExporter;
using AndesiteAvaloniaApp.Options;
using AndesiteAvaloniaApp.Services;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;

namespace AndesiteAvaloniaApp.ViewModels
{

    public partial class LocalPresentNote(INoteExporter exportService, ILocalDbService localDbService) : ViewModelBase
    {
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
        public DateTime LastChangeTime { get; set; }
        public DateTime CreationTime { get; set; }

        [RelayCommand]
        private async Task LoadData()
        {
            await GetCategory();
        }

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
    }
}