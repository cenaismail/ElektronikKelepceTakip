using ElektronikKelepceTakip.Core.Enums;
using ElektronikKelepceTakip.Data;
using Microsoft.EntityFrameworkCore;

namespace ElektronikKelepceTakip.Services.Timeline
{
    public enum TimelineCategory
    {
        Alarm,          // Sistemin ürettiği alarmlar
        Intervention,   // Görevlinin müdahaleleri: ekip yönlendirme, arama, ikaz, devir
        Notification,   // Mağdura giden otomatik mesajlar
        Session         // Giriş, çıkış
    }

    // Kayıtlar ekranındaki tek bir satır: bir alarm ya da bir işlem
    public record TimelineItem(
        DateTime Time,
        TimelineCategory Category,
        AlarmType? AlarmType,
        AlarmSeverity? Severity,
        LogType? LogType,
        string PersonName,
        string OfficerName,
        string Detail);

    // Alarmları ve işlem kayıtlarını tek bir zaman çizelgesinde birleştirir
    public class TimelineService
    {
        public List<TimelineItem> GetTimeline(DateTime? from)
        {
            using var db = new AppDbContext();

            var logs = db.LogEntries
                .Include(l => l.Officer)
                .Include(l => l.MonitoredPerson)
                .Where(l => from == null || l.Timestamp >= from)
                .ToList();

            var alarms = db.Alarms
                .Include(a => a.MonitoredPerson)
                .Where(a => from == null || a.StartTime >= from)
                .ToList();

            var items = new List<TimelineItem>();

            items.AddRange(logs.Select(l => new TimelineItem(
                l.Timestamp,
                CategoryOf(l.Type),
                null, null, l.Type,
                l.MonitoredPerson?.FullName ?? "-",
                l.Officer?.FullName ?? "Sistem",
                l.Note)));

            items.AddRange(alarms.Select(a => new TimelineItem(
                a.StartTime,
                TimelineCategory.Alarm,
                a.Type, a.Severity, null,
                a.MonitoredPerson?.FullName ?? "-",
                "Sistem",
                a.EndTime == null ? $"{a.Message} · devam ediyor" : $"{a.Message} · {a.EndTime:HH:mm:ss}'de sona erdi")));

            // En yeni en üstte
            return items.OrderByDescending(i => i.Time).ToList();
        }

        private static TimelineCategory CategoryOf(LogType type) => type switch
        {
            LogType.Login or LogType.Logout or LogType.ShiftSummaryRead => TimelineCategory.Session,
            LogType.VictimSmsSent => TimelineCategory.Notification,
            _ => TimelineCategory.Intervention
        };
    }
}
