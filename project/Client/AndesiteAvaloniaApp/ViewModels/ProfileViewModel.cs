using AndesiteAvaloniaApp.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OxideClassLibrary.DTOs;
using System.Threading.Tasks;

namespace AndesiteAvaloniaApp.ViewModels
{
    public partial class ProfileViewModel(IEditProfileService service) : ViewModelBase
    {
        private readonly IEditProfileService _editService = service;

        [ObservableProperty]
        private UserDto _userData = new();

        [ObservableProperty]
        private string _newLogin = string.Empty;

        [ObservableProperty]
        private string _newEmail = string.Empty;

        [ObservableProperty]
        private string _newPassword = string.Empty;

        [ObservableProperty]
        private string _oldPassword = string.Empty;

        [RelayCommand]
        private async Task LoadData()
        {
            UserData = await _editService.LoadUserDataAsync();
        }

        [RelayCommand]
        private async Task ChangeData()
        {
            await _editService.ChangeDataAsync(NewLogin, NewEmail);
        }

        [RelayCommand]
        private async Task ChangePassword()
        {
            await _editService.ChangePasswordAsync(OldPassword, NewPassword);
        }

        [RelayCommand]
        private async Task DeleteAccount()
        {
            await _editService.DeleteAccountAsync();
        }

        [RelayCommand]
        private void LogOut()
        {
            TokenStorage.Instance.Clear();
            _editService.CloseSession();
        }
    }
}
