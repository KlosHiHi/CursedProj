using AndesiteAvaloniaApp.Options;
using AndesiteAvaloniaApp.Services;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OxideClassLibrary.DTOs;
using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace AndesiteAvaloniaApp.ViewModels
{
    public partial class NoteRedactorViewModel(INoteNavigationService service) : ViewModelBase
    {
        private readonly INoteNavigationService _noteNavigationService = service;

        [ObservableProperty]
        public NoteDto _currentNote = new();

        private string editorPath = Path.Combine(Environment.CurrentDirectory, "Assets", "Editor", "editor.html");

        [RelayCommand]
        private async Task OpenEditorWeb(NativeWebView webView)
        {
            if (webView == null)
                return;

            webView.Navigate(new Uri(editorPath));

            CurrentNote = _noteNavigationService.Note!;

            webView.NavigationCompleted += WebView_NavigationCompleted;
            webView.WebMessageReceived += WebView_WebMessageReceived;
        }


        [RelayCommand]
        private async Task ChangeNoteTitle()
        {
            var newTitle = CurrentNote.Title;

            if (String.IsNullOrWhiteSpace(newTitle))
                return;

            await SaveChangesAsync(newTitle, "Title");
        }

        [RelayCommand]
        private async Task CloseEditorWebAsync(NativeWebView webView)
        {
            await _noteNavigationService.CloseEditorPage();

            var content = await GetNoteContentAsync(webView);

            if (content != null)
                CurrentNote.Content = content;

            await SaveChangesAsync(CurrentNote.Content, "Content");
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

        private async Task WebMessageRecive(object? sender, WebMessageReceivedEventArgs e)
        {
            var webView = sender as NativeWebView;

            using var message = JsonDocument.Parse(e.Body);

            if (message.RootElement.GetProperty("type").GetString() != "requestImage")
                return;

            var topLevel = TopLevel.GetTopLevel(GetMainTopLevel());
            if (topLevel is null)
                return;

            var files = await topLevel.StorageProvider.OpenFilePickerAsync(
                new FilePickerOpenOptions
                {
                    Title = "Выберите изображение",
                    AllowMultiple = false,
                    FileTypeFilter =
                    [
                        new FilePickerFileType("Изображения")
                        {
                            Patterns = ["*.png", "*.jpg", "*.jpeg", "*.webp", "*.gif"]
                        }
                    ]
                });

            if (files.Count == 0)
                return;

            var extension = Path.GetExtension(files[0].Name).ToLowerInvariant();
            var allowed = new[] { ".png", ".jpg", ".jpeg", ".webp", ".gif" };
            if (!allowed.Contains(extension))
                return;

            var imageDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Andesite", "Images");
            Directory.CreateDirectory(imageDirectory);

            var destination = Path.Combine(imageDirectory, $"{Guid.NewGuid():N}{extension}");

            await using (var source = await files[0].OpenReadAsync())
            await using (var target = File.Create(destination))
                await source.CopyToAsync(target);

            var imageUri = new Uri(destination).AbsoluteUri;
            var uriJson = JsonSerializer.Serialize(imageUri);
            await webView!.InvokeScript($"window.noteEditor.insertImage({uriJson});");
        }

        private async Task SaveChangesAsync(string content, string urlType)
        {
            string url = $"Notes/{urlType}/noteid={CurrentNote.NoteId}";
            string jsonString = content;
            var jsonContent = new StringContent(jsonString, Encoding.UTF8, "application/json");

            try
            {
                var response = await HttpClientOption.Client.PutAsync(url, jsonContent)
                    ?? throw new HttpRequestException();

                switch (response.StatusCode)
                {
                    case HttpStatusCode.NoContent:
                        break;
                    case HttpStatusCode.BadRequest:
                        await MessageBoxService.ShowSimpleMessageBox("При сохранении произошла ошибка", MsgBoxType.Error, "Ошибка запроса");
                        break;
                    case HttpStatusCode.NotFound:
                        await MessageBoxService.ShowSimpleMessageBox("При сохранении произошла ошибка", MsgBoxType.Error, "Не найден");
                        break;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[{ex.GetType()}] - {ex.Message}, {ex.Data}");
            }
        }

        private async void WebView_WebMessageReceived(object? sender, WebMessageReceivedEventArgs e)
        {
            await WebMessageRecive(sender, e);
        }

        private async void WebView_NavigationCompleted(object? sender, WebViewNavigationCompletedEventArgs e)
        {
            var webView = sender as NativeWebView;
            await SetEditorTheme(webView!);
            await SendDocument(webView!);
        }

        private async Task SendDocument(NativeWebView webView)
        {
            await webView!.InvokeScript($"window.noteEditor.setContent({CurrentNote.Content});");
        }

        private static async Task SetEditorTheme(NativeWebView webView)
        {
            if (Application.Current is { } app)
            {
                var activeTheme = app.ActualThemeVariant;

                bool isDark = activeTheme == ThemeVariant.Dark;
                var theme = isDark ? "dark" : "light";
                await webView!.InvokeScript($"window.noteEditor.setTheme('{theme}');");
            }
        }

        private async Task<string?> GetNoteContentAsync(NativeWebView webView)
        {
            if (webView == null)
                return null;

            var content = await webView.InvokeScript($"JSON.stringify(window.noteEditor.getJSON());");
            return content;
        }
    }
}
