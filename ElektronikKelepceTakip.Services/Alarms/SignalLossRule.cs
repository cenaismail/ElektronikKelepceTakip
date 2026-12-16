using ElektronikKelepceTakip.Core.Entities;
using ElektronikKelepceTakip.Core.Enums;

namespace ElektronikKelepceTakip.Services.Alarms
{
    // Cihazdan belirli bir süredir sinyal gelmiyorsa uyar
    public class SignalLossRule : IAlarmRule
    {
        private const int WarningSeconds = 30;
        private const int CriticalSeconds = 60;

        public IEnumerable<AlarmCheckResult> Check(MonitoredPerson person, MonitoringContext context)
        {
            double seconds = (context.Now - person.LastSignalTime).TotalSeconds;

            if (seconds >= CriticalSeconds)
                yield return new AlarmCheckResult(AlarmType.SignalLoss, AlarmSeverity.Critical,
                    $"{person.FullName}: {seconds:0} saniyedir sinyal yok");
            else if (seconds >= WarningSeconds)
                yield return new AlarmCheckResult(AlarmType.SignalLoss, AlarmSeverity.Warning,
                    $"{person.FullName}: sinyal gecikiyor ({seconds:0} sn)");
        }
    }
}