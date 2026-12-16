using ElektronikKelepceTakip.Core.Entities;
using ElektronikKelepceTakip.Core.Enums;

namespace ElektronikKelepceTakip.Services.Alarms
{
    // Emniyet biriminin sorumluluk alanı sınırına yaklaşma ve alanın dışına çıkma
    public class BoundaryRule : IAlarmRule
    {
        private const float WarningDistance = 100;

        public IEnumerable<AlarmCheckResult> Check(MonitoredPerson person, MonitoringContext context)
        {
            // En yakın kenara olan mesafe. Alanın dışındaysa negatif olur.
            float distanceToEdge = new[]
            {
                person.X,
                person.Y,
                context.AreaWidth - person.X,
                context.AreaHeight - person.Y
            }.Min();

            if (distanceToEdge <= 0)
                yield return new AlarmCheckResult(AlarmType.BoundaryExit, AlarmSeverity.Critical,
                    $"{person.FullName} sorumluluk alanının dışına çıktı");
            else if (distanceToEdge <= WarningDistance)
                yield return new AlarmCheckResult(AlarmType.BoundaryApproach, AlarmSeverity.Warning,
                    $"{person.FullName} sorumluluk alanı sınırına {distanceToEdge:0} m");
        }
    }
}