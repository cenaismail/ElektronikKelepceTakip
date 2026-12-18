using ElektronikKelepceTakip.Core.Entities;
using ElektronikKelepceTakip.Core.Enums;
using ElektronikKelepceTakip.Core.Security;

namespace ElektronikKelepceTakip.Data
{
    public static class DbSeeder
    {
        public static void Seed(AppDbContext db)
        {
            // Veriler daha önce eklendiyse tekrar ekleme
            if (db.Officers.Any())
                return;

            // --- Suç türleri ---
            var domesticViolence = new CrimeType { Name = "Aile içi şiddet", Description = "6284 sayılı Kanun kapsamında koruma tedbiri" };
            var stalking = new CrimeType { Name = "Israrlı takip", Description = "TCK 123/A" };
            var childAbuse = new CrimeType { Name = "Çocuğun cinsel istismarı", Description = "TCK 103" };
            var assault = new CrimeType { Name = "Kasten yaralama", Description = "TCK 86" };

            // --- Görevliler (demo şifresi: Demo123!) ---
            var officers = new List<Officer>
            {
                new() { BadgeNumber = "128456", Rank = "Komiser", FirstName = "Ayşe", LastName = "Yılmaz", PasswordHash = PasswordHasher.Hash("Demo123!") },
                new() { BadgeNumber = "130211", Rank = "Başkomiser", FirstName = "Ahmet", LastName = "Demir", PasswordHash = PasswordHasher.Hash("Demo123!") }
            };

            // --- Mağdurlar ---
            var elif = new Victim { FirstName = "Elif", LastName = "Kaya", Phone = "0500 000 00 11", X = 1500, Y = 300 };
            var zeynep = new Victim { FirstName = "Zeynep", LastName = "Arslan", Phone = "0500 000 00 12", X = 600, Y = 900 };
            var merve = new Victim { FirstName = "Merve", LastName = "Tunç", Phone = "0500 000 00 13", X = 1100, Y = 700 };

            // --- İzlenen kişiler ---
            var kemal = new MonitoredPerson { FirstName = "Kemal", LastName = "Aksoy", TcNo = "10000000001", Phone = "0500 000 00 01", BatteryLevel = 85, X = 1100, Y = 250, LegalBasis = LegalBasis.ProtectionOrder, CrimeType = domesticViolence };
            var serkan = new MonitoredPerson { FirstName = "Serkan", LastName = "Doğan", TcNo = "10000000002", Phone = "0500 000 00 02", BatteryLevel = 18, X = 250, Y = 1000, LegalBasis = LegalBasis.ProtectionOrder, CrimeType = domesticViolence };
            var murat = new MonitoredPerson { FirstName = "Murat", LastName = "Şahin", TcNo = "10000000003", Phone = "0500 000 00 03", BatteryLevel = 64, X = 1600, Y = 950, LegalBasis = LegalBasis.ProtectionOrder, CrimeType = stalking };
            var emre = new MonitoredPerson { FirstName = "Emre", LastName = "Bulut", TcNo = "10000000004", Phone = "0500 000 00 04", BatteryLevel = 92, X = 700, Y = 200, LegalBasis = LegalBasis.Probation, CrimeType = childAbuse };
            var hasan = new MonitoredPerson { FirstName = "Hasan", LastName = "Tekin", TcNo = "10000000005", Phone = "0500 000 00 05", BatteryLevel = 47, X = 300, Y = 500, LegalBasis = LegalBasis.JudicialControl, CrimeType = assault };

            // --- Tedbir kararları (6284) ---
            var orders = new List<ProtectionOrder>
            {
                new() { MonitoredPerson = kemal, Victim = elif, MinDistanceMeters = 300 },
                new() { MonitoredPerson = serkan, Victim = zeynep, MinDistanceMeters = 200 },
                new() { MonitoredPerson = murat, Victim = merve, MinDistanceMeters = 250 }
            };

            // --- Yasaklı bölgeler ---
            var school = new CircleZone { Name = "Atatürk İlkokulu", CenterX = 450, CenterY = 350, Radius = 120 };
            var park = new RectangleZone { Name = "Cumhuriyet Çocuk Parkı", Left = 1250, Top = 850, Width = 250, Height = 150 };

            // Çocuğa karşı suçlarda okul ve park yasak
            var rules = new List<ZoneCrimeRule>
            {
                new() { CrimeType = childAbuse, RestrictedZone = school },
                new() { CrimeType = childAbuse, RestrictedZone = park }
            };

            db.Officers.AddRange(officers);
            db.MonitoredPersons.AddRange(kemal, serkan, murat, emre, hasan);
            db.Victims.AddRange(elif, zeynep, merve);
            db.ProtectionOrders.AddRange(orders);
            db.RestrictedZones.AddRange(school, park);
            db.ZoneCrimeRules.AddRange(rules);

            db.SaveChanges();
        }

        // Risk değerlendirmesinin anlamlı olması için geçmiş tarihli, kurgusal alarmlar ve müdahaleler
        public static void SeedHistory(AppDbContext db)
        {
            // 1 günden eski bir alarm zaten varsa (daha önce eklendiyse) tekrar ekleme
            if (db.Alarms.Any(a => a.StartTime < DateTime.Now.AddDays(-1)))
                return;

            var people = db.MonitoredPersons.ToList().ToDictionary(p => p.TcNo);
            var orders = db.ProtectionOrders.ToList();
            var officer = db.Officers.OrderBy(o => o.Id).FirstOrDefault();
            if (officer == null || people.Count == 0)
                return;

            void AddAlarm(string tcNo, AlarmType type, AlarmSeverity severity, int daysAgo, int hour, string message)
            {
                if (!people.TryGetValue(tcNo, out var person))
                    return;

                var start = DateTime.Today.AddDays(-daysAgo).AddHours(hour);
                db.Alarms.Add(new Alarm
                {
                    Type = type,
                    Severity = severity,
                    Message = message,
                    StartTime = start,
                    EndTime = start.AddMinutes(6),
                    MonitoredPersonId = person.Id,
                    VictimId = orders.FirstOrDefault(o => o.MonitoredPersonId == person.Id)?.VictimId
                });
            }

            void AddLog(string tcNo, LogType type, int daysAgo, int hour, string note)
            {
                if (!people.TryGetValue(tcNo, out var person))
                    return;

                db.LogEntries.Add(new LogEntry
                {
                    Type = type,
                    Note = note,
                    Timestamp = DateTime.Today.AddDays(-daysAgo).AddHours(hour).AddMinutes(10),
                    OfficerId = officer.Id,
                    MonitoredPersonId = person.Id
                });
            }

            // Kemal: son iki haftada tekrarlayan yaklaşmalar ve bir mesafe ihlali
            AddAlarm("10000000001", AlarmType.VictimApproach, AlarmSeverity.Warning, 2, 22, "Kemal Aksoy mağdura yaklaşıyor: 410 m");
            AddAlarm("10000000001", AlarmType.VictimApproach, AlarmSeverity.Warning, 5, 23, "Kemal Aksoy mağdura yaklaşıyor: 380 m");
            AddAlarm("10000000001", AlarmType.VictimApproach, AlarmSeverity.Warning, 9, 21, "Kemal Aksoy mağdura yaklaşıyor: 430 m");
            AddAlarm("10000000001", AlarmType.VictimProximityViolation, AlarmSeverity.Critical, 12, 20, "Kemal Aksoy, Elif Kaya adlı mağdura 140 m mesafede (sınır 300 m)");
            AddLog("10000000001", LogType.TeamDispatched, 12, 20, "Kemal Aksoy için ekip yönlendirildi.");
            AddLog("10000000001", LogType.PersonWarned, 12, 21, "Kemal Aksoy ikaz edildi.");

            // Serkan: kelepçeye müdahale ve cihazı şarj etmeme
            AddAlarm("10000000002", AlarmType.Tamper, AlarmSeverity.Critical, 6, 2, "Serkan Doğan: kelepçeye müdahale edildi!");
            AddAlarm("10000000002", AlarmType.SignalLoss, AlarmSeverity.Critical, 6, 2, "Serkan Doğan: 75 saniyedir sinyal yok");
            AddAlarm("10000000002", AlarmType.LowBattery, AlarmSeverity.Critical, 3, 15, "Serkan Doğan: cihaz şarjı kritik (%12), şahıs aranmalı!");
            AddAlarm("10000000002", AlarmType.LowBattery, AlarmSeverity.Critical, 8, 14, "Serkan Doğan: cihaz şarjı kritik (%9), şahıs aranmalı!");
            AddAlarm("10000000002", AlarmType.SignalLoss, AlarmSeverity.Critical, 8, 15, "Serkan Doğan: 90 saniyedir sinyal yok");
            AddLog("10000000002", LogType.PersonCalled, 6, 3, "Serkan Doğan telefonla arandı.");

            // Murat: bir yaklaşma
            AddAlarm("10000000003", AlarmType.VictimApproach, AlarmSeverity.Warning, 4, 18, "Murat Şahin mağdura yaklaşıyor: 360 m");

            // Emre: okul bölgesine iki kez yaklaşma
            AddAlarm("10000000004", AlarmType.ZoneApproach, AlarmSeverity.Warning, 7, 15, "Emre Bulut, Atatürk İlkokulu bölgesine 40 m");
            AddAlarm("10000000004", AlarmType.ZoneApproach, AlarmSeverity.Warning, 15, 16, "Emre Bulut, Atatürk İlkokulu bölgesine 35 m");

            db.SaveChanges();
        }
    }
}
