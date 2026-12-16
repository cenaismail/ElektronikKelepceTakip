using ElektronikKelepceTakip.Core.Entities;
using ElektronikKelepceTakip.Core.Enums;

namespace ElektronikKelepceTakip.Services.Alarms
{
    // Her tıkta tüm kuralları çalıştırır.
    // Aynı durum için tekrar tekrar alarm üretmez: alarm durum başladığında açılır, durum bitince kapanır.
    public class AlarmEngine
    {
        private readonly List<IAlarmRule> _rules;
        private readonly Dictionary<string, Alarm> _activeAlarms = new();

        // Yeni bir alarm başladığında ya da bir alarmın seviyesi yükseldiğinde
        public event Action<Alarm>? AlarmRaised;
        // Bir alarmın durumu ortadan kalktığında
        public event Action<Alarm>? AlarmResolved;

        public AlarmEngine(IEnumerable<IAlarmRule> rules)
        {
            _rules = rules.ToList();
        }

        // Projedeki tüm kurallarla hazır bir motor
        public static AlarmEngine CreateDefault() => new(new IAlarmRule[]
        {
            new VictimProximityRule(),
            new ZoneRule(),
            new BoundaryRule(),
            new BatteryRule(),
            new SignalLossRule(),
            new TamperRule()
        });

        public IReadOnlyCollection<Alarm> ActiveAlarms => _activeAlarms.Values;

        public void Evaluate(IEnumerable<MonitoredPerson> people, MonitoringContext context)
        {
            var stillActive = new HashSet<string>();

            foreach (var person in people.Where(p => p.Status == MonitoringStatus.Active))
            {
                foreach (var rule in _rules)   // Çok biçimlilik: her kural kendi Check metodunu çalıştırır
                {
                    foreach (var result in rule.Check(person, context))
                    {
                        string key = BuildKey(person.Id, result);
                        stillActive.Add(key);

                        if (_activeAlarms.TryGetValue(key, out var existing))
                        {
                            bool escalated = result.Severity > existing.Severity;

                            existing.Type = result.Type;
                            existing.Severity = result.Severity;
                            existing.Message = result.Message;   // Mesafe gibi bilgiler güncellensin

                            if (escalated)
                                AlarmRaised?.Invoke(existing);
                        }
                        else
                        {
                            var alarm = new Alarm
                            {
                                Type = result.Type,
                                Severity = result.Severity,
                                Message = result.Message,
                                StartTime = context.Now,
                                MonitoredPersonId = person.Id,
                                VictimId = result.VictimId,
                                RestrictedZoneId = result.RestrictedZoneId
                            };

                            _activeAlarms[key] = alarm;
                            AlarmRaised?.Invoke(alarm);
                        }
                    }
                }
            }

            // Bu tıkta hiçbir kuralın tetiklemediği alarmlar sona erdi
            foreach (var key in _activeAlarms.Keys.Except(stillActive).ToList())
            {
                var alarm = _activeAlarms[key];
                alarm.EndTime = context.Now;
                _activeAlarms.Remove(key);
                AlarmResolved?.Invoke(alarm);
            }
        }

        // "Aynı durum" ne demek? Aynı kişi + aynı alarm grubu + aynı mağdur/bölge.
        // Böylece mağdura yaklaşma (turuncu) ihlale (kırmızı) dönüşünce yeni bir alarm değil, aynı alarmın seviyesi yükselir.
        private static string BuildKey(int personId, AlarmCheckResult result)
            => $"{personId}|{GetGroup(result.Type)}|{result.VictimId}|{result.RestrictedZoneId}";

        private static string GetGroup(AlarmType type) => type switch
        {
            AlarmType.VictimApproach or AlarmType.VictimProximityViolation => "Victim",
            AlarmType.ZoneApproach or AlarmType.ZoneViolation => "Zone",
            AlarmType.BoundaryApproach or AlarmType.BoundaryExit => "Boundary",
            _ => type.ToString()
        };
    }
}