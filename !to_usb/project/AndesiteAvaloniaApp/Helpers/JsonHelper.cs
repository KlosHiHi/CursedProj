using System.Text.Json;

namespace AndesiteAvaloniaApp.Helpers
{
    public static class JsonHelper
    {
        public static string NormalizeJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return json;

            using var document = JsonDocument.Parse(json);

            if (document.RootElement.ValueKind == JsonValueKind.String)
            {
                string? innerJson = document.RootElement.GetString();

                if (!string.IsNullOrWhiteSpace(innerJson))
                    return NormalizeJson(innerJson);
            }

            return json;
        }
    }
}
