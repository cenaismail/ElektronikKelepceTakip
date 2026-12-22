using ElektronikKelepceTakip.Core.Entities;
using ElektronikKelepceTakip.Core.Enums;
using ElektronikKelepceTakip.Data;
using ElektronikKelepceTakip.Services.AI;
using Microsoft.EntityFrameworkCore;

namespace ElektronikKelepceTakip.Services.Reports
{
    // Dönem raporunda kişi başına özet satırı
    public record PersonPeriodSummary(string PersonName, int CriticalAlarms, int WarningAlarms, int Interventions);

    // Dönem raporu: seçilen tarih aralığında neler oldu
    public record PeriodReportData(
        DateTime From,
        DateTime To,
        DateTime CreatedAt,
        string OfficerName,
        int CriticalAlarms,
        int WarningAlarms,
        int InfoAlarms,
        Dictionary<AlarmType, int> AlarmsByType,
        Dictionary<LogType, int> InterventionsByType,
        int VictimMessages,
        double? AverageResponseMinutes,
        List<PersonPeriodSummary> People,
        List<Alarm> CriticalList)
    {
        public int TotalAlarms => CriticalAlarms + WarningAlarms + InfoAlarms;
        public int TotalInterventions => InterventionsByType.Values.Sum();
    }

    // Kişi risk raporu: bir yükümlünün bilgileri, tedbir kararı, risk puanı ve son 30 günü
    public record PersonReportData(
        MonitoredPerson Person,
        ProtectionOrder? Order,
        RiskProfile Risk,
        RiskNarrative? Narrative,
        List<Alarm> Alarms,
        List<LogEntry> Interventions,
        DateTime CreatedAt,
        string OfficerName);

    // Raporların verisini veritabanından toplar. PDF'e nasıl yazılacağını bilmez:
    // veri (bu sınıf) ile görünüm (PDF belgeleri) birbirinden ayrı.
    public class ReportService
    {
        private static readonly LogType[] InterventionTypes =
        {
            LogType.TeamDispatched, LogType.VictimCalled, LogType.PersonCalled,
            LogType.PersonWarned, LogType.Transfer
        };

        public List<MonitoredPerson> GetPeople()
        {
            using var db = new AppDbContext();
            return db.MonitoredPersons
                .OrderBy(p => p.FirstName).ThenBy(p => p.LastName)
                .ToList();
        }

        public PeriodReportData BuildPeriodReport(DateTime from, DateTime to, string officerName)
        {
            // Bitiş gününün tamamı dahil olsun
            var start = from.Date;
            var end = to.Date.AddDays(1);

            using var db = new AppDbContext();

            var alarms = db.Alarms
                .Include(a => a.MonitoredPerson)
                .Where(a => a.StartTime >= start && a.StartTime < end)
                .OrderBy(a => a.StartTime)
                .ToList();

            var logs = db.LogEntries
                .Include(l => l.MonitoredPerson)
                .Where(l => l.Timestamp >= start && l.Timestamp < end)
                .ToList();

            var interventions = logs.Where(l => InterventionTypes.Contains(l.Type)).ToList();

            // Kişi bazında özet: en çok kritik alarmı olan en üstte
            var people = alarms
                .GroupBy(a => a.MonitoredPersonId)
                .Select(g => new PersonPeriodSummary(
                    g.First().MonitoredPerson?.FullName ?? "-",
                    g.Count(a => a.Severity == AlarmSeverity.Critical),
                    g.Count(a => a.Severity == AlarmSeverity.Warning),
                    interventions.Count(l => l.MonitoredPersonId == g.Key)))
                .OrderByDescending(p => p.CriticalAlarms)
                .ThenByDescending(p => p.WarningAlarms)
                .ToList();

            var critical = alarms.Where(a => a.Severity == AlarmSeverity.Critical).ToList();

            return new PeriodReportData(
                start,
                to.Date,
                DateTime.Now,
                officerName,
                critical.Count,
                alarms.Count(a => a.Severity == AlarmSeverity.Warning),
                alarms.Count(a => a.Severity == AlarmSeverity.Info),
                alarms.GroupBy(a => a.Type).ToDictionary(g => g.Key, g => g.Count()),
                interventions.GroupBy(l => l.Type).ToDictionary(g => g.Key, g => g.Count()),
                logs.Count(l => l.Type == LogType.VictimSmsSent),
                AverageResponseMinutes(critical, interventions),
                people,
                critical);
        }

        public PersonReportData BuildPersonReport(int personId, string officerName)
        {
            var since = DateTime.Now.AddDays(-30);

            using var db = new AppDbContext();

            var person = db.MonitoredPersons
                .Include(p => p.CrimeType)
                .First(p => p.Id == personId);

            // IsActive veritabanında bir sütun değil, hesaplanan bir özellik: önce listeye çekip sonra süzüyoruz
            var order = db.ProtectionOrders
                .Include(o => o.Victim)
                .Where(o => o.MonitoredPersonId == personId)
                .ToList()
                .FirstOrDefault(o => o.IsActive);

            var activeAlarms = db.Alarms.Where(a => a.EndTime == null).ToList();
            var risk = new RiskProfileBuilder().Build(person, order, activeAlarms);

            var alarms = db.Alarms
                .Where(a => a.MonitoredPersonId == personId && a.StartTime >= since)
                .OrderByDescending(a => a.StartTime)
                .ToList();

            var interventions = db.LogEntries
                .Include(l => l.Officer)
                .Where(l => l.MonitoredPersonId == personId && l.Timestamp >= since && InterventionTypes.Contains(l.Type))
                .OrderByDescending(l => l.Timestamp)
                .ToList();

            return new PersonReportData(person, order, risk, null, alarms, interventions, DateTime.Now, officerName);
        }

        // Kritik alarm ile aynı kişiye yapılan ilk müdahale arasındaki ortalama süre.
        // "Olay yaşanmadan müdahale" hedefinin ne kadar tuttuğunu gösteren ölçü.
        private static double? AverageResponseMinutes(List<Alarm> criticalAlarms, List<LogEntry> interventions)
        {
            var durations = new List<double>();
            foreach (var alarm in criticalAlarms)
            {
                var first = interventions
                    .Where(l => l.MonitoredPersonId == alarm.MonitoredPersonId && l.Timestamp >= alarm.StartTime)
                    .OrderBy(l => l.Timestamp)
                    .FirstOrDefault();

                if (first != null && first.Timestamp - alarm.StartTime < TimeSpan.FromHours(2))
                    durations.Add((first.Timestamp - alarm.StartTime).TotalMinutes);
            }
            return durations.Count == 0 ? null : durations.Average();
        }
    }
}
