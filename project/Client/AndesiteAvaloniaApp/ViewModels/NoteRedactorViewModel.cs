using AndesiteAvaloniaApp.Options;
using AndesiteAvaloniaApp.Services;
using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OxideClassLibrary.DTOs;
using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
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

        private async void WebView_NavigationCompleted(object? sender, WebViewNavigationCompletedEventArgs e)
        {
            var webView = sender as NativeWebView;
            var result = await webView!.InvokeScript($"window.noteEditor.setContent({CurrentNote.Content});");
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
