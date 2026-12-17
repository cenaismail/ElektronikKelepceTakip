using ElektronikKelepceTakip.Core.Entities;
using ElektronikKelepceTakip.Core.Enums;
using ElektronikKelepceTakip.Data;

namespace ElektronikKelepceTakip.Services.Intervention
{
    // Görevlinin yaptığı müdahaleleri (ekip yönlendirme, arama, ikaz) zaman damgasıyla kayıt altına alır
    public class InterventionService
    {
        public void Record(Officer officer, LogType type, int? personId, int? alarmId, string note)
        {
            using var db = new AppDbContext();
            db.LogEntries.Add(new LogEntry
            {
                Type = type,
                Note = note,
                OfficerId = officer.Id,          // Officer nesnesi değil Id: başka bir context'ten geldi
                MonitoredPersonId = personId,
                AlarmId = alarmId
            });
            db.SaveChanges();
        }
    }
}
