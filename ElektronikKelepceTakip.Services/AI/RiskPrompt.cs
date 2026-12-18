using System.Text;
using ElektronikKelepceTakip.Core.Enums;

namespace ElektronikKelepceTakip.Services.AI
{
    // Yapay zekâya gönderilen talimatlar ve veri
    internal static class RiskPrompt
    {
        public const string System =
            "Sen bir emniyet biriminde elektronik izleme görevlilerine yardımcı olan bir karar destek asistanısın. " +
            "Veriler bir eğitim projesine ait kurgusal bir simülasyondan geliyor. " +
            "Görevin, verilen sayıları ve etkenleri yorumlayarak kısa, sakin ve profesyonel bir Türkçe değerlendirme yazmak. " +
            "Sadece verilen bilgilere dayan; bilgi uydurma, sayıları ve risk puanını değiştirme. " +
            "Kişi hakkında kesin hüküm verme ve onu etiketleme; olgusal bir dil kullan. " +
            "Önerilerin görevliye yönelik, uygulanabilir ve mağdurun güvenliğini öncelikleyen adımlar olsun.";

        public static string BuildUserMessage(RiskProfile p)
        {
            var text = new StringBuilder();
            text.AppendLine("Aşağıdaki kurgusal izleme verilerini değerlendir.");
            text.AppendLine();
            text.AppendLine($"Kişi: {p.Initials}");
            text.AppendLine($"Yasal durum: {LegalBasisText(p.LegalBasis)}");
            text.AppendLine($"Suç türü: {p.CrimeType}");

            if (p.MinDistanceMeters.HasValue)
                text.AppendLine($"Tedbir: Mağdura {p.MinDistanceMeters} m'den fazla yaklaşamaz. Şu anki mesafe: {p.CurrentDistanceMeters:0} m.");
            else
                text.AppendLine("Mağdura yönelik bir tedbir kararı yok.");

            text.AppendLine($"Hesaplanan risk puanı: {p.Score}/100 ({LevelText(p.Level)})");
            text.AppendLine("Puanı oluşturan etkenler:");
            foreach (var factor in p.Factors)
                text.AppendLine($"- {factor.Description} (+{factor.Points})");
            if (p.Factors.Count == 0)
                text.AppendLine("- Belirgin bir risk etkeni yok");

            text.AppendLine("Son 30 gündeki alarmlar:");
            foreach (var pair in p.AlarmCounts.OrderByDescending(x => x.Value))
                text.AppendLine($"- {AlarmText(pair.Key)}: {pair.Value}");
            if (p.AlarmCounts.Count == 0)
                text.AppendLine("- Yok");

            text.AppendLine($"Son 30 gündeki görevli müdahalesi: {p.Interventions30Days}");
            text.AppendLine($"Cihaz pili: %{p.BatteryLevel}");
            text.AppendLine();
            text.AppendLine("Yanıtını şu üç başlıkla ve en fazla 130 kelimeyle yaz:");
            text.AppendLine("Durum özeti: (2-3 cümle)");
            text.AppendLine("Dikkat edilecek örüntüler: (en fazla 3 madde)");
            text.AppendLine("Önerilen adımlar: (en fazla 3 madde)");
            text.AppendLine("Maddeler için '•' kullan. Markdown kullanma.");
            return text.ToString();
        }

        public static string LevelText(RiskLevel level) => level switch
        {
            RiskLevel.High => "yüksek",
            RiskLevel.Medium => "orta",
            _ => "düşük"
        };

        public static string LegalBasisText(LegalBasis basis) => basis switch
        {
            LegalBasis.Probation => "Hükümlü, denetimli serbestlik",
            LegalBasis.JudicialControl => "Sanık, adli kontrol",
            LegalBasis.ProtectionOrder => "Yükümlü, 6284 sayılı Kanun kapsamında koruma tedbiri",
            _ => basis.ToString()
        };

        private static string AlarmText(AlarmType type) => type switch
        {
            AlarmType.VictimApproach => "Mağdura yaklaşma",
            AlarmType.VictimProximityViolation => "Mağdur mesafe ihlali",
            AlarmType.PanicButton => "Mağdurun panik butonu",
            AlarmType.LowBattery => "Düşük pil",
            AlarmType.ZoneApproach => "Yasaklı bölgeye yaklaşma",
            AlarmType.ZoneViolation => "Yasaklı bölge ihlali",
            AlarmType.BoundaryApproach => "Sorumluluk alanı sınırına yaklaşma",
            AlarmType.BoundaryExit => "Sorumluluk alanı dışına çıkma",
            AlarmType.SignalLoss => "Sinyal kaybı",
            AlarmType.Tamper => "Kelepçeye müdahale",
            _ => type.ToString()
        };
    }
}
