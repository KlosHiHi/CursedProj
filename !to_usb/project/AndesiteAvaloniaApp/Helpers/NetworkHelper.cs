using System;
using System.Net.Http;
using System.Threading.Tasks;

namespace AndesiteAvaloniaApp.Helpers
{
    public static class NetworkHelper
    {
        private static readonly HttpClient _httpClient = new()
        {
            Timeout = TimeSpan.FromSeconds(15)
        };

        public static async Task<bool> IsInternetAvailableAsync()
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Head, "https://ya.ru");
                using var response = await _httpClient.SendAsync(request);
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }
    }
}
