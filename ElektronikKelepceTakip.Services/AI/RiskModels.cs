using ElektronikKelepceTakip.Core.Enums;

namespace ElektronikKelepceTakip.Services.AI
{
    public enum RiskLevel
    {
        Low,
        Medium,
        High
    }

    // Puanı oluşturan bir etken: "Son 30 günde 3 yaklaşma uyarısı" → +12 puan
    public record RiskFactor(string Description, int Points);

    // Kod tarafından hesaplanan, yapay zekâya gönderilen bilgiler.
    // Mahremiyet: isim yok, sadece baş harfler ve sayılar.
    public record RiskProfile(
        string Initials,
        LegalBasis LegalBasis,
        string CrimeType,
        int? MinDistanceMeters,
        float? CurrentDistanceMeters,
        Dictionary<AlarmType, int> AlarmCounts,
        int Violations30Days,
        int Approaches30Days,
        int Approaches24Hours,
        int Interventions30Days,
        int BatteryLevel,
        bool CurrentlyCritical,
        List<RiskFactor> Factors,
        int Score,
        RiskLevel Level);

    // Yapay zekânın (ya da çevrimdışı servisin) ürettiği değerlendirme metni
    public record RiskNarrative(string Text, string Source, string? Warning = null);
}
