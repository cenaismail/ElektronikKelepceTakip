using ElektronikKelepceTakip.Core.Enums;

namespace ElektronikKelepceTakip.Core.Entities
{
    public class LogEntry
    {
        public int Id { get; set; }
        public LogType Type { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.Now;
        public string Note { get; set; } = string.Empty;

        // İşlemi yapan görevli (sistemin otomatik işlemlerinde boş)
        public int? OfficerId { get; set; }
        public Officer? Officer { get; set; }

        // İlgili kişi ve alarm (varsa)
        public int? MonitoredPersonId { get; set; }
        public MonitoredPerson? MonitoredPerson { get; set; }

        public int? AlarmId { get; set; }
        public Alarm? Alarm { get; set; }
    }
}