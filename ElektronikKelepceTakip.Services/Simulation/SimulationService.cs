using ElektronikKelepceTakip.Core.Entities;
using ElektronikKelepceTakip.Core.Enums;
using ElektronikKelepceTakip.Data;
using ElektronikKelepceTakip.Services.Alarms;
using ElektronikKelepceTakip.Services.Notifications;
using Microsoft.EntityFrameworkCore;

namespace ElektronikKelepceTakip.Services.Simulation
{
    public class SimulationService
    {
        private const float WalkSpeed = 1.4f;          // İnsan yürüme hızı (m/sn)
        private const float VictimSpeed = 0.6f;        // Mağdur daha yavaş, daha az hareketli
        private const float EdgeMargin = 120f;         // Rastgele yürüyüşte kenara bu kadar yaklaşınca geri dön
        private const float StopNearVictim = 30f;      // Yaklaşma senaryosunda mağdura bu kadar kala dur
        private const int BatteryDrainSeconds = 60;    // Her 60 simülasyon saniyesinde pil %1 azalır

        private readonly AlarmEngine _alarmEngine;
        private readonly INotificationService _notifications;
        private readonly Random _random = new();

        private readonly Dictionary<int, float> _personHeadings = new();   // Kişi Id → yürüme yönü (radyan)
        private readonly Dictionary<int, float> _victimHeadings = new();
        private readonly Dictionary<int, int> _approachTargets = new();     // Demo: kişi Id → yaklaştığı mağdur Id
        private readonly HashSet<int> _leavingArea = new();                 // Demo: alanı terk eden kişiler
        private readonly HashSet<int> _signalLost = new();                  // Demo: sinyali kesilen kişiler
        private readonly List<Alarm> _manualAlarms = new();                 // Panik butonu gibi elle kapanan alarmlar
        private float _batteryTimer;

        public List<MonitoredPerson> People { get; private set; } = new();
        public List<Victim> Victims { get; private set; } = new();
        public MonitoringContext Context { get; } = new();

        // Demo için zaman hızlandırıcı: 10 = gerçeğin 10 katı hızlı
        public float SpeedMultiplier { get; set; } = 10f;

        public IReadOnlyList<Alarm> ActiveAlarms => _alarmEngine.ActiveAlarms.Concat(_manualAlarms).ToList();

        public event Action? Ticked;                     // Her tıkta: ekran yeniden çizilsin
        public event Action<Alarm>? AlarmRaised;
        public event Action<Alarm>? AlarmResolved;
        public event Action<string>? ErrorOccurred;

        public SimulationService(AlarmEngine alarmEngine, INotificationService notifications)
        {
            _alarmEngine = alarmEngine;
            _notifications = notifications;

            _alarmEngine.AlarmRaised += OnAlarmRaised;
            _alarmEngine.AlarmResolved += OnAlarmResolved;
        }

        // =====================================================================
        // Yükleme ve kaydetme
        // =====================================================================
        public void Load()
        {
            using var db = new AppDbContext();

            People = db.MonitoredPersons
                .Include(p => p.CrimeType)
                .Where(p => p.Status == MonitoringStatus.Active)
                .ToList();
            Victims = db.Victims.ToList();

            // Aynı context'te yüklendikleri için EF Core, tedbir kararlarının Victim ve
            // MonitoredPerson alanlarını yukarıdaki listelerdeki nesnelerle kendisi eşleştirir.
            Context.ProtectionOrders = db.ProtectionOrders.ToList();
            Context.Zones = db.RestrictedZones.ToList();
            Context.ZoneCrimeRules = db.ZoneCrimeRules.ToList();

            foreach (var person in People)
            {
                _personHeadings[person.Id] = RandomAngle();
                person.LastSignalTime = DateTime.Now;
            }

            foreach (var victim in Victims)
            {
                _victimHeadings[victim.Id] = RandomAngle();
                victim.LastSignalTime = DateTime.Now;
            }
        }

        // Konumları ve pil seviyelerini veritabanına yazar (simülasyon durduğunda çağrılır)
        public void SaveState()
        {
            try
            {
                using var db = new AppDbContext();

                foreach (var p in People)
                {
                    db.MonitoredPersons.Where(x => x.Id == p.Id).ExecuteUpdate(s => s
                        .SetProperty(x => x.X, p.X)
                        .SetProperty(x => x.Y, p.Y)
                        .SetProperty(x => x.BatteryLevel, p.BatteryLevel)
                        .SetProperty(x => x.IsTampered, p.IsTampered));
                }

                foreach (var v in Victims)
                {
                    db.Victims.Where(x => x.Id == v.Id).ExecuteUpdate(s => s
                        .SetProperty(x => x.X, v.X)
                        .SetProperty(x => x.Y, v.Y));
                }
            }
            catch (Exception ex)
            {
                ErrorOccurred?.Invoke($"Konumlar kaydedilemedi: {ex.Message}");
            }
        }

        // =====================================================================
        // Bir simülasyon adımı
        // =====================================================================
        public void Tick(float realSeconds)
        {
            float seconds = realSeconds * SpeedMultiplier;
            Context.Now = DateTime.Now;

            foreach (var person in People)
                MovePerson(person, seconds);

            foreach (var victim in Victims)
                MoveVictim(victim, seconds);

            UpdateBatteries(seconds);
            UpdateSignals();

            _alarmEngine.Evaluate(People, Context);
            Ticked?.Invoke();
        }

        private void MovePerson(MonitoredPerson person, float seconds)
        {
            float heading;

            if (_approachTargets.TryGetValue(person.Id, out int victimId))
            {
                // Demo senaryosu: doğrudan mağdura doğru yürü
                var victim = Victims.First(v => v.Id == victimId);
                float dx = victim.X - person.X;
                float dy = victim.Y - person.Y;
                if (MathF.Sqrt(dx * dx + dy * dy) <= StopNearVictim)
                    return;

                heading = MathF.Atan2(dy, dx);
            }
            else if (_leavingArea.Contains(person.Id))
            {
                // Demo senaryosu: en yakın kenara doğru yürü
                heading = HeadingToNearestEdge(person.X, person.Y);
            }
            else
            {
                // Normal durum: yumuşak dönüşlerle rastgele yürüyüş
                heading = _personHeadings[person.Id] + RandomTurn();
                if (IsNearEdge(person.X, person.Y))
                    heading = HeadingToCenter(person.X, person.Y);
            }

            _personHeadings[person.Id] = heading;
            (person.X, person.Y) = Step(person.X, person.Y, heading, WalkSpeed * seconds);
        }

        private void MoveVictim(Victim victim, float seconds)
        {
            float heading = _victimHeadings[victim.Id] + RandomTurn();
            if (IsNearEdge(victim.X, victim.Y))
                heading = HeadingToCenter(victim.X, victim.Y);

            _victimHeadings[victim.Id] = heading;
            (victim.X, victim.Y) = Step(victim.X, victim.Y, heading, VictimSpeed * seconds);
        }

        private void UpdateBatteries(float seconds)
        {
            _batteryTimer += seconds;
            if (_batteryTimer < BatteryDrainSeconds)
                return;

            _batteryTimer -= BatteryDrainSeconds;
            foreach (var person in People)
                person.BatteryLevel = Math.Max(0, person.BatteryLevel - 1);
        }

        private void UpdateSignals()
        {
            // Sinyali kesilmiş olanlar hariç herkes "şu an sinyal gönderdi"
            foreach (var person in People.Where(p => !_signalLost.Contains(p.Id) && p.BatteryLevel > 0))
                person.LastSignalTime = Context.Now;

            foreach (var victim in Victims)
                victim.LastSignalTime = Context.Now;
        }

        // =====================================================================
        // Demo senaryoları (sunumda olayları istediğin anda tetiklemek için)
        // =====================================================================
        public void StartApproach(int personId, int victimId)
        {
            _leavingArea.Remove(personId);
            _approachTargets[personId] = victimId;
        }

        public void StartLeavingArea(int personId)
        {
            _approachTargets.Remove(personId);
            _leavingArea.Add(personId);
        }

        public void StopScenario(int personId)
        {
            _approachTargets.Remove(personId);
            _leavingArea.Remove(personId);
        }

        public void SetSignalLost(int personId, bool lost)
        {
            if (lost) _signalLost.Add(personId);
            else _signalLost.Remove(personId);
        }

        public void SetTampered(int personId, bool tampered)
            => People.First(p => p.Id == personId).IsTampered = tampered;

        public void MovePersonTo(int personId, float x, float y)
        {
            var person = People.First(p => p.Id == personId);
            person.X = x;
            person.Y = y;
        }

        // Mağdurun cihazındaki panik butonu
        public void TriggerPanicButton(int victimId)
        {
            var order = Context.ProtectionOrders.FirstOrDefault(o => o.VictimId == victimId && o.IsActive);
            if (order == null)
                return;

            var victim = Victims.First(v => v.Id == victimId);
            var alarm = new Alarm
            {
                Type = AlarmType.PanicButton,
                Severity = AlarmSeverity.Critical,
                Message = $"{victim.FullName} panik butonuna bastı!",
                StartTime = DateTime.Now,
                MonitoredPersonId = order.MonitoredPersonId,
                VictimId = victimId
            };

            _manualAlarms.Add(alarm);
            OnAlarmRaised(alarm);
        }

        // Görevli müdahale edince panik alarmını kapatır
        public void ResolveManualAlarm(Alarm alarm)
        {
            if (!_manualAlarms.Remove(alarm))
                return;

            alarm.EndTime = DateTime.Now;
            OnAlarmResolved(alarm);
        }

        // =====================================================================
        // Alarm olayları: kaydet, mağdura haber ver, ekrana bildir
        // =====================================================================
        private void OnAlarmRaised(Alarm alarm)
        {
            SaveAlarm(alarm);

            bool isVictimDanger = alarm.VictimId.HasValue
                && alarm.Type != AlarmType.PanicButton
                && alarm.Severity >= AlarmSeverity.Warning;

            if (isVictimDanger)
                NotifyVictim(alarm);

            AlarmRaised?.Invoke(alarm);
        }

        private void OnAlarmResolved(Alarm alarm)
        {
            SaveAlarm(alarm);
            AlarmResolved?.Invoke(alarm);
        }

        private void NotifyVictim(Alarm alarm)
        {
            var victim = Victims.First(v => v.Id == alarm.VictimId);

            string message = alarm.Severity == AlarmSeverity.Critical
                ? "ACİL: Hakkında tedbir kararı bulunan kişi çok yakınınızda. Polis ekibi yönlendiriliyor. Güvenli bir yerde kalın, gerekirse 112'yi arayın."
                : "UYARI: Hakkında tedbir kararı bulunan kişi bulunduğunuz bölgeye yaklaşıyor. Lütfen güvenli bir yere geçin.";

            _notifications.SendSms(victim.FullName, victim.Phone, message);
            AddLog(LogType.VictimSmsSent, $"{victim.FullName} adlı mağdura otomatik uyarı gönderildi.", alarm);
        }

        private void SaveAlarm(Alarm alarm)
        {
            try
            {
                using var db = new AppDbContext();
                if (alarm.Id == 0)
                    db.Alarms.Add(alarm);        // Yeni alarm
                else
                    db.Alarms.Update(alarm);     // Seviyesi yükseldi ya da bitti
                db.SaveChanges();
            }
            catch (Exception ex)
            {
                ErrorOccurred?.Invoke($"Alarm kaydedilemedi: {ex.Message}");
            }
        }

        private void AddLog(LogType type, string note, Alarm alarm)
        {
            try
            {
                using var db = new AppDbContext();
                db.LogEntries.Add(new LogEntry
                {
                    Type = type,
                    Note = note,
                    MonitoredPersonId = alarm.MonitoredPersonId,
                    AlarmId = alarm.Id
                });
                db.SaveChanges();
            }
            catch (Exception ex)
            {
                ErrorOccurred?.Invoke($"Kayıt yazılamadı: {ex.Message}");
            }
        }

        // =====================================================================
        // Hareket hesapları
        // =====================================================================
        private (float X, float Y) Step(float x, float y, float heading, float distance)
        {
            float newX = x + MathF.Cos(heading) * distance;
            float newY = y + MathF.Sin(heading) * distance;

            // Alanın dışına taşmasın: kenarda kalsın (sınır alarmı burada tetiklenir)
            newX = Math.Clamp(newX, 0, Context.AreaWidth);
            newY = Math.Clamp(newY, 0, Context.AreaHeight);
            return (newX, newY);
        }

        private bool IsNearEdge(float x, float y)
            => x < EdgeMargin || y < EdgeMargin || x > Context.AreaWidth - EdgeMargin || y > Context.AreaHeight - EdgeMargin;

        private float HeadingToCenter(float x, float y)
            => MathF.Atan2(Context.AreaHeight / 2 - y, Context.AreaWidth / 2 - x);

        private float HeadingToNearestEdge(float x, float y)
        {
            float left = x, top = y, right = Context.AreaWidth - x, bottom = Context.AreaHeight - y;
            float min = new[] { left, top, right, bottom }.Min();

            if (min == left) return MathF.PI;           // Sola
            if (min == right) return 0;                 // Sağa
            if (min == top) return -MathF.PI / 2;       // Yukarı (ekranda Y aşağı doğru artar)
            return MathF.PI / 2;                        // Aşağı
        }

        private float RandomAngle() => (float)(_random.NextDouble() * Math.PI * 2);
        private float RandomTurn() => (float)(_random.NextDouble() - 0.5) * 0.6f;
    }
}