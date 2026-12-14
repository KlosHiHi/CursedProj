using AndesiteAvaloniaApp.Services;
using Avalonia;
using Avalonia.Styling;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;

namespace AndesiteAvaloniaApp.ViewModels
{
    public partial class SettingViewModel : ViewModelBase
    {
        [RelayCommand]
        private static async Task ChangeAppTheme(string appTheme)
        {
            try
            {
                if (Application.Current is not null)
                {
                    Application.Current.RequestedThemeVariant = appTheme switch
                    {
                        "dark" => ThemeVariant.Dark,
                        "light" => ThemeVariant.Light,
                        "default" => ThemeVariant.Default,
                        _ => throw new InvalidDataException(),
                    };
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[{ex.GetType()}] - {ex.Message}, {ex.Data}");
                await MessageBoxService.ShowSimpleMessageBox("При изменении настроек произошла ошибка", MsgBoxType.Error);
            }
        }

        [RelayCommand]
        private async Task ChangeAutoSave()
        {

        }

        [RelayCommand]
        private async Task ChangeDeleteConfirm()
        {

        }

        [RelayCommand]
        private void OpenLocalDir()
        {
            string folderPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Andesite");

            if (Directory.Exists(folderPath))
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "explorer.exe",
                    Arguments = $"\"{folderPath}\"",
                    UseShellExecute = true
                });
            }
        }
    }
}
