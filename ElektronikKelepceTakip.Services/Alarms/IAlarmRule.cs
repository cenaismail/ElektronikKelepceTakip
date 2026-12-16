using ElektronikKelepceTakip.Core.Entities;
using ElektronikKelepceTakip.Core.Enums;

namespace ElektronikKelepceTakip.Services.Alarms
{
    // Bir kuralın "bu kişi için şu an alarm gerekiyor mu?" sorusuna verdiği cevap
    public record AlarmCheckResult(
        AlarmType Type,
        AlarmSeverity Severity,
        string Message,
        int? VictimId = null,
        int? RestrictedZoneId = null);

    // Tüm alarm kurallarının uyması gereken sözleşme
    public interface IAlarmRule
    {
        IEnumerable<AlarmCheckResult> Check(MonitoredPerson person, MonitoringContext context);
    }
}