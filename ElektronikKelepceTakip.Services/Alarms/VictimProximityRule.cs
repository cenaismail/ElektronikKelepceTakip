using ElektronikKelepceTakip.Core.Entities;
using ElektronikKelepceTakip.Core.Enums;

namespace ElektronikKelepceTakip.Services.Alarms
{
    // 6284: Yükümlünün mağdura mahkemenin belirlediği mesafeden fazla yaklaşması
    public class VictimProximityRule : IAlarmRule
    {
        public IEnumerable<AlarmCheckResult> Check(MonitoredPerson person, MonitoringContext context)
        {
            var activeOrders = context.ProtectionOrders
                .Where(o => o.MonitoredPersonId == person.Id && o.IsActive);

            foreach (var order in activeOrders)
            {
                float dx = person.X - order.Victim.X;
                float dy = person.Y - order.Victim.Y;
                float distance = MathF.Sqrt(dx * dx + dy * dy);
                int limit = order.MinDistanceMeters;

                if (distance <= limit)
                    yield return new AlarmCheckResult(AlarmType.VictimProximityViolation, AlarmSeverity.Critical,
                        $"{person.FullName}, {order.Victim.FullName} adlı mağdura {distance:0} m mesafede (sınır {limit} m)",
                        VictimId: order.VictimId);
                else if (distance <= limit * 1.5f)
                    yield return new AlarmCheckResult(AlarmType.VictimApproach, AlarmSeverity.Warning,
                        $"{person.FullName} mağdura yaklaşıyor: {distance:0} m",
                        VictimId: order.VictimId);
                else if (distance <= limit * 2f)
                    yield return new AlarmCheckResult(AlarmType.VictimApproach, AlarmSeverity.Info,
                        $"{person.FullName} mağdura yakın: {distance:0} m",
                        VictimId: order.VictimId);
            }
        }
    }
}