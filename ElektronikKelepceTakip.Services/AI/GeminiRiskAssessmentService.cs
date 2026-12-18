using System.Net.Http.Json;
using System.Text.Json;

namespace ElektronikKelepceTakip.Services.AI
{
    // Google Gemini API ile değerlendirme üretir
    public class GeminiRiskAssessmentService : IRiskAssessmentService
    {
        // HttpClient uygulama boyunca tek bir tane olmalı (her istekte yenisini oluşturmak bağlantıları tüketir)
        private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(45) };

        private readonly string _apiKey;
        private readonly string _model;

        public GeminiRiskAssessmentService(string apiKey, string model)
        {
            _apiKey = apiKey;
            _model = model;
        }

        public string Name => $"Google Gemini ({_model})";

        public async Task<RiskNarrative> GenerateAsync(RiskProfile profile, CancellationToken cancellationToken = default)
        {
            var body = new
            {
                systemInstruction = new { parts = new[] { new { text = RiskPrompt.System } } },
                contents = new[]
                {
                    new { role = "user", parts = new[] { new { text = RiskPrompt.BuildUserMessage(profile) } } }
                },
                generationConfig = new
                {
                    temperature = 0.3,
                    maxOutputTokens = 2048,
                    // Kısa bir değerlendirme için derin düşünmeye gerek yok: cevap çok daha hızlı gelir
                    thinkingConfig = new { thinkingLevel = "low" }
                }
            };

            string url = $"https://generativelanguage.googleapis.com/v1beta/models/{_model}:generateContent";
            using var request = new HttpRequestMessage(HttpMethod.Post, url);
            request.Headers.Add("x-goog-api-key", _apiKey);   // Anahtar adreste değil başlıkta gider
            request.Content = JsonContent.Create(body);

            using var response = await Http.SendAsync(request, cancellationToken);
            string json = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
                throw new InvalidOperationException($"Gemini isteği başarısız oldu (HTTP {(int)response.StatusCode}: {ReadErrorMessage(json)})");

            // Yanıt: candidates[0].content.parts[*].text
            using var document = JsonDocument.Parse(json);
            var parts = document.RootElement
                .GetProperty("candidates")[0]
                .GetProperty("content")
                .GetProperty("parts");

            string text = string.Concat(parts.EnumerateArray()
                .Where(part => !(part.TryGetProperty("thought", out var thought) && thought.ValueKind == JsonValueKind.True))
                .Select(part => part.TryGetProperty("text", out var value) ? value.GetString() : ""));

            if (string.IsNullOrWhiteSpace(text))
                throw new InvalidOperationException("Gemini boş bir yanıt döndürdü");

            return new RiskNarrative(text.Trim(), Name);
        }

        // Gemini hata yanıtındaki açıklamayı okur: { "error": { "message": "..." } }
        private static string ReadErrorMessage(string json)
        {
            try
            {
                using var document = JsonDocument.Parse(json);
                return document.RootElement.GetProperty("error").GetProperty("message").GetString() ?? "bilinmeyen hata";
            }
            catch
            {
                return "bilinmeyen hata";
            }
        }
    }
}
