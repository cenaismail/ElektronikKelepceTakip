namespace ElektronikKelepceTakip.Services.AI
{
    // Önce asıl servisi (Gemini) dener; hata olursa yedek servise (çevrimdışı) geçer.
    // Kendisi de aynı arayüzü uyguladığı için ekran hangisiyle konuştuğunu bilmez.
    public class FallbackRiskAssessmentService : IRiskAssessmentService
    {
        private readonly IRiskAssessmentService _primary;
        private readonly IRiskAssessmentService _fallback;

        public FallbackRiskAssessmentService(IRiskAssessmentService primary, IRiskAssessmentService fallback)
        {
            _primary = primary;
            _fallback = fallback;
        }

        public string Name => _primary.Name;

        public async Task<RiskNarrative> GenerateAsync(RiskProfile profile, CancellationToken cancellationToken = default)
        {
            try
            {
                return await _primary.GenerateAsync(profile, cancellationToken);
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                var offline = await _fallback.GenerateAsync(profile, cancellationToken);
                return offline with { Warning = $"Yapay zekâ servisine ulaşılamadı ({ex.Message}). Çevrimdışı değerlendirme gösteriliyor." };
            }
        }
    }
}
