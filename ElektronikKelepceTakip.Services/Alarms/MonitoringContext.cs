using ElektronikKelepceTakip.Core.Entities;

namespace ElektronikKelepceTakip.Services.Alarms
{
    // Kuralların ihtiyaç duyduğu ortak veriler
    public class MonitoringContext
    {
        public List<ProtectionOrder> ProtectionOrders { get; set; } = new();
        public List<RestrictedZone> Zones { get; set; } = new();
        public List<ZoneCrimeRule> ZoneCrimeRules { get; set; } = new();
        public DateTime Now { get; set; } = DateTime.Now;

        // Emniyet biriminin sorumluluk alanı (metre)
        public float AreaWidth { get; set; } = 2000;
        public float AreaHeight { get; set; } = 1200;
    }
}