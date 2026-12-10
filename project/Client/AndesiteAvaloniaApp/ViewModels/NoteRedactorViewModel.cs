using AndesiteAvaloniaApp.Options;
using AndesiteAvaloniaApp.Services;
using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OxideClassLibrary.DTOs;
using OxideClassLibrary.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net.Http.Json;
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

        [RelayCommand]
        private async Task CloseEditorWebAsync(NativeWebView webView)
        {
            await _noteNavigationService.CloseEditorPage();

            var content = await GetNoteContentAsync(webView);

            if (content != null)
                CurrentNote.Content = content;

            string url = $"Notes/Content/noteid={CurrentNote.NoteId}";

            string jsonContent = CurrentNote.Content;

            try
            {
                var response = await HttpClientOption.Client.PutAsJsonAsync(url, jsonContent)
                    ?? throw new NotImplementedException();

                switch (response.StatusCode)
                {
                    case System.Net.HttpStatusCode.NoContent:
                        await MessageBoxService.ShowSimpleMessageBox("При сохранении произошла ошибка");
                        break;
                    case System.Net.HttpStatusCode.BadRequest:
                        await MessageBoxService.ShowSimpleMessageBox("При сохранении произошла ошибка");
                        break;
                    case System.Net.HttpStatusCode.NotFound:
                        break;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[{ex.GetType()}] - {ex.Message}, {ex.Data}");
            }
        }
    }
}
