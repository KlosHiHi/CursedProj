using AndesiteAvaloniaApp.Options;
using Avalonia.Controls;
using Avalonia.Xaml.Interactions.Custom;
using OxideClassLibrary.DTOs;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.Http.Json;
using System.Text;
using System.Threading.Tasks;

namespace AndesiteAvaloniaApp.Services
{
    public interface IEditProfileService
    {
        Action LogoutAction { get; set; }

        void CloseSession();
        Task ChangeDataAsync(string login, string email);
        Task<UserDto> LoadUserDataAsync();
        Task ChangePasswordAsync(string oldPassword, string newPassword);
        Task DeleteAccountAsync();
    }
    public class EditProfileService() : IEditProfileService
    {
        public Action LogoutAction { get; set; } = null!;

        public async Task ChangeDataAsync(string login, string email)
        {

        }

        public async Task ChangePasswordAsync(string oldPassword, string newPassword)
        {

        }

        public async Task DeleteAccountAsync()
        {

        }

        public async Task<UserDto> LoadUserDataAsync()
        {
            var userId = TokenStorage.Instance.GetUserId();
            string url = $"Users/userId={userId}";

            try
            {
                var response = await HttpClientOption.Client.GetFromJsonAsync<UserDto>(url);
                return response is null ? throw new ArgumentNullException() : response;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[{ex.GetType()}] - {ex.Message}, {ex.Data}");
                await MessageBoxService.ShowSimpleMessageBox("При загрузке данных произошла ошибка", MsgBoxType.Error);
                return null!;
            }
        }

        public void CloseSession()
        {
            LogoutAction?.Invoke();
        }
    }
}
