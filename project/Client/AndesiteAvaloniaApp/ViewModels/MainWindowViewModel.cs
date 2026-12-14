using AndesiteAvaloniaApp.Helpers;
using AndesiteAvaloniaApp.Options;
using AndesiteAvaloniaApp.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Diagnostics;
using System.Net;
using System.Threading.Tasks;

namespace AndesiteAvaloniaApp.ViewModels
{
    public partial class MainWindowViewModel : ViewModelBase
    {
        private LoginViewModel _loginView = null!;
        private MenuViewModel _menuView = null!;
        private LocalMenuViewModel _localView = null!;
        public event Action<string>? OnLoginSuccess;
        public event Action? OnLogout;

        [ObservableProperty]
        private ViewModelBase? _currentPage;

        public MainWindowViewModel()
        {
            Configuration();
            StartSession();
        }

        private async void StartSession()
        {
            bool hasInternet = await NetworkHelper.IsInternetAvailableAsync();

            if (!hasInternet)
            {
                CurrentPage = null;
                return;
            }

            if (!LocalNotesState.Instance.IsLocalNotesSaves())
            {
                CurrentPage = null;
                return;
            }

            if (await CheckAuth())
            {
                CurrentPage = _menuView;
            }
            else
            {
                CurrentPage = _loginView;
            }
        }

        private void Configuration()
        {
            OnLoginSuccess += MainWindowViewModel_OnLoginSuccess;
            OnLogout += MainWindowViewModel_OnLogout;

            var authService = ServiceLocator.ServiceProvider.GetRequiredService<IAuthService>();
            authService.LoginAction = OnLoginSuccess;

            var profileService = ServiceLocator.ServiceProvider.GetRequiredService<IEditProfileService>();
            profileService.LogoutAction = OnLogout;

            _menuView = ServiceLocator.ServiceProvider.GetRequiredService<MenuViewModel>();
            _loginView = ServiceLocator.ServiceProvider.GetRequiredService<LoginViewModel>();
            _localView = ServiceLocator.ServiceProvider.GetRequiredService<LocalMenuViewModel>();
        }

        private static async Task<bool> CheckAuth()
        {
            var jwt = TokenStorage.Instance.Token;

            if (String.IsNullOrWhiteSpace(jwt))
                return false;

            try
            {
                using var responce = await HttpClientOption.Client.GetAsync("Login/CheckToken");

                return responce.StatusCode switch
                {
                    HttpStatusCode.Unauthorized => false,
                    HttpStatusCode.OK => true,
                    _ => false
                };
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[{ex.GetType()}] - {ex.Message}, {ex.Data}");
                return false;
            }
        }

        private void MainWindowViewModel_OnLogout()
        {
            CurrentPage = _loginView;
        }

        private void MainWindowViewModel_OnLoginSuccess(string result)
        {
            if (result == "create_local")
                CurrentPage = _localView;
            else
                CurrentPage = _menuView;
        }
    }
}
