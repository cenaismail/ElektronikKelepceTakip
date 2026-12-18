using System.IO;
using System.Text.Json;
using ElektronikKelepceTakip.Services.AI;

namespace ElektronikKelepceTakip.Helpers
{
    // Ayarlara bakarak hangi yapay zekâ servisinin kullanılacağına karar verir
    public static class AiServiceFactory
    {
        private const string DefaultModel = "gemini-3.8-flash";

        public static IRiskAssessmentService Create()
        {
            var offline = new OfflineRiskAssessmentService();
            var (apiKey, model) = ReadGeminiSettings();

            // Anahtar yoksa doğrudan çevrimdışı; varsa önce Gemini, hata olursa çevrimdışı
            if (string.IsNullOrWhiteSpace(apiKey))
                return offline;

            return new FallbackRiskAssessmentService(new GeminiRiskAssessmentService(apiKey, model), offline);
        }

        // Anahtar iki yerden okunabilir: appsettings.json ya da GEMINI_API_KEY ortam değişkeni
        private static (string? ApiKey, string Model) ReadGeminiSettings()
        {
            string? apiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
            string model = DefaultModel;

            string path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
            if (!File.Exists(path))
                return (apiKey, model);

            try
            {
                using var document = JsonDocument.Parse(File.ReadAllText(path));
                if (document.RootElement.TryGetProperty("Gemini", out var gemini))
                {
                    if (gemini.TryGetProperty("ApiKey", out var key) && !string.IsNullOrWhiteSpace(key.GetString()))
                        apiKey = key.GetString();
                    if (gemini.TryGetProperty("Model", out var name) && !string.IsNullOrWhiteSpace(name.GetString()))
                        model = name.GetString()!;
                }
            }
            catch
            {
                // Ayar dosyası bozuksa çevrimdışı servisle devam edilir
            }

            return (apiKey, model);
        }
    }
}
