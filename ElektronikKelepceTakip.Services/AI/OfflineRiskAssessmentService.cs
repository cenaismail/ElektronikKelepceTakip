using System.Text;

namespace ElektronikKelepceTakip.Services.AI
{
    // İnternet ya da API anahtarı yokken kural tabanlı bir değerlendirme üretir
    public class OfflineRiskAssessmentService : IRiskAssessmentService
    {
        public string Name => "Çevrimdışı kural tabanlı değerlendirme";

        public Task<RiskNarrative> GenerateAsync(RiskProfile profile, CancellationToken cancellationToken = default)
        {
            var text = new StringBuilder();

            text.AppendLine("Durum özeti:");
            text.Append($"{profile.Initials} {RiskPrompt.LevelText(profile.Level)} risk grubunda (puan {profile.Score}/100). ");
            if (profile.MinDistanceMeters.HasValue)
                text.Append($"Hakkında mağdura {profile.MinDistanceMeters} m yaklaşmama tedbiri var; şu anki mesafe {profile.CurrentDistanceMeters:0} m. ");
            text.AppendLine($"Son 30 günde {profile.Violations30Days} ihlal ve {profile.Approaches30Days} yaklaşma uyarısı kaydedildi.");
            text.AppendLine();

            text.AppendLine("Dikkat edilecek örüntüler:");
            if (profile.Factors.Count == 0)
                text.AppendLine("• Belirgin bir risk örüntüsü yok.");
            foreach (var factor in profile.Factors.Take(3))
                text.AppendLine($"• {factor.Description}");
            text.AppendLine();

            text.AppendLine("Önerilen adımlar:");
            foreach (var step in SuggestSteps(profile).Take(3))
                text.AppendLine($"• {step}");

            return Task.FromResult(new RiskNarrative(text.ToString().Trim(), Name));
        }

        private static IEnumerable<string> SuggestSteps(RiskProfile profile)
        {
            if (profile.Level == RiskLevel.High)
            {
                yield return "Kişiyi öncelikli takip listesine alın, devriye ekibini bölgeye yakın tutun.";
                if (profile.MinDistanceMeters.HasValue)
                    yield return "Mağdurla iletişimi sıklaştırın ve güvenlik planını birlikte gözden geçirin.";
            }
            else if (profile.Level == RiskLevel.Medium)
            {
                yield return "Yaklaşma uyarılarını yakından izleyin.";
                yield return "Kişiyi arayarak tedbir kararının koşullarını hatırlatın.";
            }
            else
            {
                yield return "Rutin takibe devam edin.";
            }

            if (profile.AlarmCounts.ContainsKey(Core.Enums.AlarmType.Tamper))
                yield return "Kelepçenin fiziksel kontrolünü yaptırın.";
            if (profile.BatteryLevel < 30)
                yield return "Cihazın şarj edilmesini sağlayın.";
        }
    }
}
