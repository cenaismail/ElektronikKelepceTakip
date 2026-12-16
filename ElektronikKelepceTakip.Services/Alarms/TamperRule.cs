using ElektronikKelepceTakip.Core.Entities;
using ElektronikKelepceTakip.Core.Enums;

namespace ElektronikKelepceTakip.Services.Alarms
{
    // Kelepçe kesildi ya da çıkarıldı: 6284'te bu da tedbir ihlali sayılır
    public class TamperRule : IAlarmRule
    {
        public IEnumerable<AlarmCheckResult> Check(MonitoredPerson person, MonitoringContext context)
        {
            if (person.IsTampered)
                yield return new AlarmCheckResult(AlarmType.Tamper, AlarmSeverity.Critical,
                    $"{person.FullName}: kelepçeye müdahale edildi!");
        }
    }
}