using ElektronikKelepceTakip.Core.Enums;

namespace ElektronikKelepceTakip.Helpers
{
    // Enum değerlerinin ekranda gösterilecek Türkçe karşılıkları.
    // Aynı adlı metodun farklı parametre türleriyle yazılması: aşırı yükleme (overloading).
    public static class DisplayText
    {
        public static string Of(AlarmType type) => type switch
        {
            AlarmType.VictimApproach => "Mağdura yaklaşma",
            AlarmType.VictimProximityViolation => "Mağdur mesafe ihlali",
            AlarmType.PanicButton => "Panik butonu",
            AlarmType.LowBattery => "Düşük pil",
            AlarmType.ZoneApproach => "Yasaklı bölgeye yaklaşma",
            AlarmType.ZoneViolation => "Yasaklı bölge ihlali",
            AlarmType.BoundaryApproach => "Sorumluluk alanı sınırı",
            AlarmType.BoundaryExit => "Sorumluluk alanı dışında",
            AlarmType.SignalLoss => "Sinyal kaybı",
            AlarmType.Tamper => "Kelepçeye müdahale",
            _ => type.ToString()
        };

        public static string Of(LegalBasis basis) => basis switch
        {
            LegalBasis.Probation => "Hükümlü · Denetimli serbestlik",
            LegalBasis.JudicialControl => "Sanık · Adli kontrol",
            LegalBasis.ProtectionOrder => "Yükümlü · 6284 koruma tedbiri",
            _ => basis.ToString()
        };

        public static string Of(MonitoringStatus status) => status switch
        {
            MonitoringStatus.Active => "Aktif",
            MonitoringStatus.Transferred => "Devredildi",
            MonitoringStatus.Completed => "Takip sona erdi",
            _ => status.ToString()
        };

        public static string Of(LogType type) => type switch
        {
            LogType.Login => "Giriş",
            LogType.Logout => "Çıkış",
            LogType.ShiftSummaryRead => "Vardiya özeti okundu",
            LogType.TeamDispatched => "Ekip yönlendirildi",
            LogType.VictimCalled => "Mağdur arandı",
            LogType.VictimSmsSent => "Mağdura otomatik SMS",
            LogType.PersonCalled => "Kişi arandı",
            LogType.PersonWarned => "İkaz edildi",
            LogType.Transfer => "Devir",
            LogType.RiskAssessed => "Risk değerlendirmesi",
            _ => type.ToString()
        };

        public static Color ColorOf(AlarmSeverity severity) => severity switch
        {
            AlarmSeverity.Critical => AppColors.Critical,
            AlarmSeverity.Warning => AppColors.Warning,
            _ => AppColors.Info
        };
    }
}
