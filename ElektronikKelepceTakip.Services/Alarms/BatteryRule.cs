using ElektronikKelepceTakip.Core.Entities;
using ElektronikKelepceTakip.Core.Enums;

namespace ElektronikKelepceTakip.Services.Alarms
{
    // Pil bitmeden önce uyar: pil biterse kişi takipten düşer
    public class BatteryRule : IAlarmRule
    {
        private const int CriticalLevel = 20;
        private const int WarningLevel = 30;

        public IEnumerable<AlarmCheckResult> Check(MonitoredPerson person, MonitoringContext context)
        {
            if (person.BatteryLevel < CriticalLevel)
                yield return new AlarmCheckResult(AlarmType.LowBattery, AlarmSeverity.Critical,
                    $"{person.FullName}: cihaz şarjı kritik (%{person.BatteryLevel}), şahıs aranmalı!");
            else if (person.BatteryLevel < WarningLevel)
                yield return new AlarmCheckResult(AlarmType.LowBattery, AlarmSeverity.Warning,
                    $"{person.FullName}: pil azalıyor (%{person.BatteryLevel})");
        }
    }
}