using ElektronikKelepceTakip.Core.Enums;

namespace ElektronikKelepceTakip.Core.Entities
{
    public class Alarm
    {
        public int Id { get; set; }
        public AlarmType Type { get; set; }
        public AlarmSeverity Severity { get; set; }
        public string Message { get; set; } = string.Empty;

        public DateTime StartTime { get; set; } = DateTime.Now;
        public DateTime? EndTime { get; set; }      // Alarm bitince dolar

        // Alarmı tetikleyen kişi (her zaman var)
        public int MonitoredPersonId { get; set; }
        public MonitoredPerson MonitoredPerson { get; set; } = null!;

        // İlgili mağdur ya da bölge (alarm türüne göre biri olabilir ya da hiçbiri)
        public int? VictimId { get; set; }
        public Victim? Victim { get; set; }

        public int? RestrictedZoneId { get; set; }
        public RestrictedZone? RestrictedZone { get; set; }

        public bool IsActive => EndTime == null;
    }
}