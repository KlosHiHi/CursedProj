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
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Webp;
using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace AndesiteAvaloniaApp.ViewModels
{
    public partial class NoteRedactorViewModel(INoteNavigationService service, ILocalDbService localDbService) : ViewModelBase
    {
        private readonly INoteNavigationService _noteNavigationService = service;
        private readonly ILocalDbService _localDbService = localDbService;

        private readonly string[] _allowedExtensions = ["*.png", "*.jpg", "*.jpeg", "*.webp", "*.gif"];
        private readonly string _fileWebpExt = ".webp";

        private readonly WebpEncoder _encoder = new()
        {
            Quality = 80,
            FileFormat = WebpFileFormatType.Lossless
        };

        [ObservableProperty]
        public NoteDto _currentNote = new();

        private string editorPath = Path.Combine(Environment.CurrentDirectory, "Assets", "Editor", "editor.html");
        private string viewerPath = Path.Combine(Environment.CurrentDirectory, "Assets", "Editor", "viewer.html");

        [RelayCommand]
        private async Task OpenEditorWeb(NativeWebView webView)
        {
            if (webView == null)
                return;

            CurrentNote = _noteNavigationService.Note!;
            var path = CurrentNote.Role == "Зритель" ? viewerPath : editorPath;

            webView.Navigate(new Uri(path));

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

            await _localDbService.UpdateNoteTitleAsync(CurrentNote.NoteId, newTitle);
            await SaveChangesAsync(newTitle, "Title");
        }

        [RelayCommand]
        private async Task CloseEditorWebAsync(NativeWebView webView)
        {
            if (!(CurrentNote.Role == "Зритель"))
            {
                var content = await GetNoteContentAsync(webView);

                if (content != null)
                    CurrentNote.Content = content;

                await _localDbService.UpdateNoteContentAsync(CurrentNote.NoteId, CurrentNote.Content);
                await SaveChangesAsync(CurrentNote.Content, "Content");
            }

            await _noteNavigationService.CloseEditorPage();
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

        private async Task<string?> GetFilePathAsync()
        {
            try
            {
                var topLevel = TopLevel.GetTopLevel(GetMainTopLevel())
                    ?? throw new InvalidOperationException();

                var files = await topLevel.StorageProvider.OpenFilePickerAsync(
                    new FilePickerOpenOptions
                    {
                        Title = "Выберите изображение",
                        AllowMultiple = false,
                        FileTypeFilter =
                        [
                            new FilePickerFileType("Изображения")
                            {
                                Patterns = _allowedExtensions
                            }
                        ]
                    });

                if (files.Count == 0)
                    throw new InvalidDataException();

                return files[0].Path.LocalPath;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[{ex.GetType()}] - {ex.Message}, {ex.Data}");
                await MessageBoxService.ShowSimpleMessageBox("При открытии изображения произошла ошибка", MsgBoxType.Error);
                return null;
            }
        }

        private async Task WebMessageRecive(object? sender, WebMessageReceivedEventArgs e)
        {
            try
            {
                var webView = sender as NativeWebView;

                using var message = JsonDocument.Parse(e.Body);

                if (message.RootElement.GetProperty("type").GetString() != "requestImage")
                    return;

                var webpDestination = await ConvertImageToWebp()
                    ?? throw new InvalidOperationException();

                await SendImageAsync(webpDestination);
                await LoadImageToEditorAsync(webView!, webpDestination);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[{ex.GetType()}] - {ex.Message}, {ex.Data}");
                await MessageBoxService.ShowSimpleMessageBox("При работе с изображением произошла ошибка", MsgBoxType.Error);
            }

        }

        private static async Task SendImageAsync(string imagePath)
        {
            var imageId = Path.GetFileNameWithoutExtension(imagePath);
            var userId = TokenStorage.Instance.GetUserId();
            string url = $"NoteImages/userid={userId}&imageId={imageId}";

            try
            {
                using var formData = new MultipartFormDataContent();
                await using var fileStream = File.OpenRead(imagePath);
                using var fileContent = new StreamContent(fileStream);

                fileContent.Headers.ContentType = new MediaTypeHeaderValue("image/webp");

                formData.Add(fileContent, "image", imagePath);

                var response = await HttpClientOption.Client.PostAsync(url, formData);
                response.EnsureSuccessStatusCode();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[{ex.GetType()}] - {ex.Message}, {ex.Data}");
                await MessageBoxService.ShowSimpleMessageBox("При отправке изображения на сервер произошла ошибка", MsgBoxType.Error);
            }
        }


        private async Task<string?> ConvertImageToWebp()
        {
            try
            {
                var filePath = await GetFilePathAsync()
                    ?? throw new InvalidDataException();

                var extension = Path.GetExtension(filePath).ToLowerInvariant();
                if (_allowedExtensions.Contains(extension))
                    throw new InvalidDataException();

                var imageDirectory = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Andesite", "Images");

                Directory.CreateDirectory(imageDirectory);

                var webpDestination = Path.Combine(imageDirectory, $"{Guid.NewGuid():N}{_fileWebpExt}");

                using var image = await SixLabors.ImageSharp.Image.LoadAsync(filePath);
                await image.SaveAsWebpAsync(webpDestination, _encoder);
                return webpDestination;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[{ex.GetType()}] - {ex.Message}, {ex.Data}");
                await MessageBoxService.ShowSimpleMessageBox("При обработке изображения произошла ошибка", MsgBoxType.Error);
                return null;
            }
        }

        private static async Task LoadImageToEditorAsync(NativeWebView webView, string webpDestination)
        {
            try
            {
                var imageUri = new Uri(webpDestination).AbsoluteUri;
                var uriJson = JsonSerializer.Serialize(imageUri);
                await webView!.InvokeScript($"window.noteEditor.insertImage({uriJson});");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[{ex.GetType()}] - {ex.Message}, {ex.Data}");
                await MessageBoxService.ShowSimpleMessageBox("При загрузке изображения произошла ошибка", MsgBoxType.Error, "Ошибка загрузки");
            }
        }

        private async Task SaveChangesAsync(string content, string urlType)
        {
            string url = $"Notes/{urlType}/noteid={CurrentNote.NoteId}";
            string jsonString = content;
            var jsonContent = new StringContent(jsonString, Encoding.UTF8, "application/json");

            try
            {
                var response = urlType switch
                {
                    "Title" => await HttpClientOption.Client.PutAsJsonAsync(url, content),
                    "Content" => await HttpClientOption.Client.PutAsync(url, jsonContent) ?? throw new HttpRequestException(),
                    _ => throw new NotImplementedException()
                };

                response.EnsureSuccessStatusCode();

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
            var jsonLiteral = JsonSerializer.Serialize(CurrentNote.Content);
            await webView!.InvokeScript($"window.note{(CurrentNote.Role == "Зритель" ? "Viewer" : "Editor")}.setContent({jsonLiteral});");
        }

        private async Task SetEditorTheme(NativeWebView webView)
        {
            if (Application.Current is { } app)
            {
                var activeTheme = app.ActualThemeVariant;

                bool isDark = activeTheme == ThemeVariant.Dark;
                var theme = isDark ? "dark" : "light";
                await webView!.InvokeScript($"window.note{(CurrentNote.Role == "Зритель" ? "Viewer" : "Editor")}.setTheme('{theme}');");
            }
        }

        private static async Task<string?> GetNoteContentAsync(NativeWebView webView)
        {
            if (webView == null)
                return null;

            var content = await webView.InvokeScript($"JSON.stringify(window.noteEditor.getJSON());");
            return content;
        }
    }
}
