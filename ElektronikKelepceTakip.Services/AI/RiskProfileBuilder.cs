using ElektronikKelepceTakip.Core.Entities;
using ElektronikKelepceTakip.Core.Enums;
using ElektronikKelepceTakip.Data;

namespace ElektronikKelepceTakip.Services.AI
{
    // Kişinin son 30 gününü veritabanından toplar ve risk puanını hesaplar.
    // Sayıları ve puanı KOD hesaplar; yapay zekâ sadece bu bilgileri yorumlar.
    public class RiskProfileBuilder
    {
        public RiskProfile Build(MonitoredPerson person, ProtectionOrder? order, IEnumerable<Alarm> activeAlarms)
        {
            var since30Days = DateTime.Now.AddDays(-30);
            var since24Hours = DateTime.Now.AddHours(-24);

            using var db = new AppDbContext();

            var alarms = db.Alarms
                .Where(a => a.MonitoredPersonId == person.Id && a.StartTime >= since30Days)
                .ToList();

            int interventions = db.LogEntries.Count(l =>
                l.MonitoredPersonId == person.Id && l.Timestamp >= since30Days &&
                (l.Type == LogType.TeamDispatched || l.Type == LogType.PersonCalled || l.Type == LogType.PersonWarned));

            var counts = alarms.GroupBy(a => a.Type).ToDictionary(g => g.Key, g => g.Count());
            int Count(params AlarmType[] types) => types.Sum(t => counts.GetValueOrDefault(t));

            int violations = Count(AlarmType.VictimProximityViolation, AlarmType.ZoneViolation, AlarmType.BoundaryExit);
            int approaches = Count(AlarmType.VictimApproach, AlarmType.ZoneApproach);
            int approaches24Hours = alarms.Count(a => a.StartTime >= since24Hours &&
                (a.Type == AlarmType.VictimApproach || a.Type == AlarmType.VictimProximityViolation));
            int tamper = Count(AlarmType.Tamper);
            int signalLoss = Count(AlarmType.SignalLoss);
            int panic = Count(AlarmType.PanicButton);
            bool currentlyCritical = activeAlarms.Any(a => a.MonitoredPersonId == person.Id && a.Severity == AlarmSeverity.Critical);

            float? distance = null;
            if (order != null)
            {
                float dx = person.X - order.Victim.X;
                float dy = person.Y - order.Victim.Y;
                distance = MathF.Sqrt(dx * dx + dy * dy);
            }

            // Puan tablosu: her etken kaç puan getiriyor
            var factors = new List<RiskFactor>();
            if (order != null)
                factors.Add(new($"6284 kapsamında mağdura {order.MinDistanceMeters} m yaklaşmama tedbiri var", 25));
            if (violations > 0)
                factors.Add(new($"Son 30 günde {violations} ihlal (mağdur mesafesi, yasaklı bölge ya da alan dışı)", Math.Min(30, violations * 12)));
            if (approaches > 0)
                factors.Add(new($"Son 30 günde {approaches} yaklaşma uyarısı", Math.Min(20, approaches * 4)));
            if (approaches24Hours >= 2)
                factors.Add(new($"Son 24 saatte {approaches24Hours} kez mağdura yaklaştı (tekrarlayan örüntü)", 15));
            if (tamper > 0)
                factors.Add(new($"Kelepçeye {tamper} kez müdahale edildi", 15));
            if (panic > 0)
                factors.Add(new($"Mağdur {panic} kez panik butonuna bastı", 15));
            if (signalLoss >= 2)
                factors.Add(new($"{signalLoss} kez sinyal kaybı", 8));
            if (currentlyCritical)
                factors.Add(new("Şu anda aktif bir kritik alarmı var", 15));
            if (person.BatteryLevel < 30)
                factors.Add(new($"Cihaz pili düşük (%{person.BatteryLevel})", 5));

            int score = Math.Min(100, factors.Sum(f => f.Points));
            var level = score >= 60 ? RiskLevel.High
                : score >= 30 ? RiskLevel.Medium
                : RiskLevel.Low;

            return new RiskProfile(
                Initials: $"{person.FirstName[0]}.{person.LastName[0]}.",
                LegalBasis: person.LegalBasis,
                CrimeType: person.CrimeType?.Name ?? "-",
                MinDistanceMeters: order?.MinDistanceMeters,
                CurrentDistanceMeters: distance,
                AlarmCounts: counts,
                Violations30Days: violations,
                Approaches30Days: approaches,
                Approaches24Hours: approaches24Hours,
                Interventions30Days: interventions,
                BatteryLevel: person.BatteryLevel,
                CurrentlyCritical: currentlyCritical,
                Factors: factors.OrderByDescending(f => f.Points).ToList(),
                Score: score,
                Level: level);
        }
    }
}
