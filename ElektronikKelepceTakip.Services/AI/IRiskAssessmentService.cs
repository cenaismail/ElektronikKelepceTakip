namespace ElektronikKelepceTakip.Services.AI
{
    // Risk profilini yorumlayıp okunabilir bir değerlendirme üreten servislerin sözleşmesi
    public interface IRiskAssessmentService
    {
        string Name { get; }

        Task<RiskNarrative> GenerateAsync(RiskProfile profile, CancellationToken cancellationToken = default);
    }
}
