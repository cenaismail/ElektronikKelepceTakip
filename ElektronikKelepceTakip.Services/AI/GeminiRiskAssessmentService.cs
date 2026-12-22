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

        // Ana model yoğunsa denenecek yedek model (o da ücretsiz katmanda)
        private const string BackupModel = "gemini-3.5-flash-lite";

        // Geçici hatalar: 503 model yoğun, 429 çok sık istek, 500 sunucu hatası → tekrar denemeye değer
        private static readonly int[] TemporaryErrors = { 429, 500, 503 };

        public string Name => $"Google Gemini ({_model})";

        public async Task<RiskNarrative> GenerateAsync(RiskProfile profile, CancellationToken cancellationToken = default)
        {
            // Tüm denemeler için üst sınır: görevli bir dakikadan fazla beklemesin
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(60));

            var models = _model == BackupModel ? new[] { _model } : new[] { _model, BackupModel };
            Exception? lastError = null;

            // Önce ana model (2 deneme), olmazsa yedek model (2 deneme)
            foreach (var model in models)
            {
                for (int attempt = 1; attempt <= 2; attempt++)
                {
                    try
                    {
                        return await SendAsync(model, profile, timeout.Token);
                    }
                    catch (GeminiException ex) when (TemporaryErrors.Contains(ex.StatusCode))
                    {
                        lastError = ex;
                        if (attempt < 2)
                            await Task.Delay(TimeSpan.FromSeconds(3), timeout.Token);   // kısa bekleyip tekrar dene
                    }
                }
            }

            // Hiçbiri olmadı: FallbackRiskAssessmentService bunu yakalayıp çevrimdışı yoruma geçer
            throw lastError ?? new InvalidOperationException("Gemini yanıt vermedi");
        }

        private async Task<RiskNarrative> SendAsync(string model, RiskProfile profile, CancellationToken cancellationToken)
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

            string url = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent";
            using var request = new HttpRequestMessage(HttpMethod.Post, url);
            request.Headers.Add("x-goog-api-key", _apiKey);   // Anahtar adreste değil başlıkta gider
            request.Content = JsonContent.Create(body);

            using var response = await Http.SendAsync(request, cancellationToken);
            string json = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
                throw new GeminiException((int)response.StatusCode, ReadErrorMessage(json));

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

            // Kaynakta hangi modelin cevap verdiği yazsın (yedeğe geçildiyse görünsün)
            return new RiskNarrative(text.Trim(), $"Google Gemini ({model})");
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

    // Gemini'nin döndürdüğü HTTP hatası. Durum kodunu taşır: geçici mi kalıcı mı ayırt edebilelim diye.
    public class GeminiException : Exception
    {
        public int StatusCode { get; }

        public GeminiException(int statusCode, string message)
            : base($"Gemini isteği başarısız oldu (HTTP {statusCode}: {message})")
        {
            StatusCode = statusCode;
        }
    }
}
