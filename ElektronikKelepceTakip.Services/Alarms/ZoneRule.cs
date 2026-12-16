using ElektronikKelepceTakip.Core.Entities;
using ElektronikKelepceTakip.Core.Enums;

namespace ElektronikKelepceTakip.Services.Alarms
{
    // Suç türüne göre yasaklı bölgelere yaklaşma ve girme
    public class ZoneRule : IAlarmRule
    {
        private const float WarningDistance = 50;
        private const float InfoDistance = 100;

        public IEnumerable<AlarmCheckResult> Check(MonitoredPerson person, MonitoringContext context)
        {
            // Bu kişinin suç türü için yasak olan bölgeler
            var forbiddenZoneIds = context.ZoneCrimeRules
                .Where(r => r.CrimeTypeId == person.CrimeTypeId)
                .Select(r => r.RestrictedZoneId)
                .ToHashSet();

            foreach (var zone in context.Zones.Where(z => forbiddenZoneIds.Contains(z.Id)))
            {
                // Çok biçimlilik: daire mi dikdörtgen mi bilmeden mesafe soruyoruz
                float distance = zone.DistanceFrom(person.X, person.Y);

                if (distance <= 0)
                    yield return new AlarmCheckResult(AlarmType.ZoneViolation, AlarmSeverity.Critical,
                        $"{person.FullName} yasaklı bölgede: {zone.Name}", RestrictedZoneId: zone.Id);
                else if (distance <= WarningDistance)
                    yield return new AlarmCheckResult(AlarmType.ZoneApproach, AlarmSeverity.Warning,
                        $"{person.FullName}, {zone.Name} bölgesine {distance:0} m", RestrictedZoneId: zone.Id);
                else if (distance <= InfoDistance)
                    yield return new AlarmCheckResult(AlarmType.ZoneApproach, AlarmSeverity.Info,
                        $"{person.FullName}, {zone.Name} bölgesine yakın", RestrictedZoneId: zone.Id);
            }
        }
    }
}