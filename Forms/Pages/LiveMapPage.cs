using ElektronikKelepceTakip.Controls;
using ElektronikKelepceTakip.Core.Entities;
using ElektronikKelepceTakip.Core.Enums;
using ElektronikKelepceTakip.Helpers;
using ElektronikKelepceTakip.Services.AI;
using ElektronikKelepceTakip.Services.Intervention;
using ElektronikKelepceTakip.Services.Notifications;
using ElektronikKelepceTakip.Services.Simulation;

namespace ElektronikKelepceTakip.Forms.Pages
{
    public class LiveMapPage : PageBase
    {
        private readonly SimulationService _simulation;
        private readonly MapCanvas _map = new() { Dock = DockStyle.Fill };
        private readonly PersonCard _card;
        private readonly AlarmListPanel _alarmPanel;
        private readonly System.Windows.Forms.Timer _timer = new() { Interval = 500 };   // Saniyede 2 tık
        private readonly Button _btnSimulation;
        private readonly Label _lblStats;
        private DateTime _lastTick;

        public override string Title => "Canlı harita";

        public LiveMapPage(SimulationService simulation, SimulatedSmsService sms, Officer officer, IRiskAssessmentService riskService)
        {
            _simulation = simulation;
            _map.Attach(simulation);

            // --- Üst araç çubuğu ---
            var toolbar = new Panel { Dock = DockStyle.Top, Height = 52, Padding = new Padding(24, 8, 24, 8), BackColor = AppColors.PageBack };

            _btnSimulation = new Button
            {
                Text = "▶  Simülasyonu başlat",
                Dock = DockStyle.Left,
                Width = 200,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(24, 95, 165),
                ForeColor = Color.White,
                Font = new Font("Segoe UI Semibold", 9.75f),
                Cursor = Cursors.Hand
            };
            _btnSimulation.FlatAppearance.BorderSize = 0;
            _btnSimulation.Click += (s, e) => ToggleSimulation();

            _lblStats = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(16, 0, 0, 0),
                ForeColor = AppColors.SecondaryText,
                Font = new Font("Segoe UI", 10)
            };

            var btnReset = new Button
            {
                Text = "↺  Demoyu sıfırla",
                Dock = DockStyle.Left,
                Width = 160,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(38, 42, 50),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9.75f),
                Cursor = Cursors.Hand
            };
            btnReset.FlatAppearance.BorderColor = Color.FromArgb(58, 61, 69);
            btnReset.Click += (s, e) =>
            {
                _simulation.ResetDemo();
                _card.Visible = false;
                _map.SelectedPersonId = null;
            };
            var spacer = new Panel { Dock = DockStyle.Left, Width = 10, BackColor = AppColors.PageBack };

            // Dock=Left elemanlar eklenme sırasının tersine dizilir: en son eklenen en solda
            toolbar.Controls.Add(btnReset);
            toolbar.Controls.Add(spacer);
            toolbar.Controls.Add(_btnSimulation);
            toolbar.Controls.Add(_lblStats);
            _lblStats.BringToFront();

            // --- Sağ panel: aktif alarmlar ve mağdura giden mesajlar ---
            _alarmPanel = new AlarmListPanel(simulation, sms) { Dock = DockStyle.Right, Width = 340 };
            _alarmPanel.AlarmSelected += alarm => OpenCardFor(alarm.MonitoredPersonId);

            // --- Harita ve üzerinde açılan detay kartı ---
            var mapHolder = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24, 0, 16, 24), BackColor = AppColors.PageBack };
            mapHolder.Controls.Add(_map);

            _card = new PersonCard(simulation, new InterventionService(), officer, riskService) { Visible = false };
            mapHolder.Controls.Add(_card);
            _card.BringToFront();   // Kart haritanın üstünde dursun
            _card.CardClosed += () =>
            {
                _map.SelectedPersonId = null;
                _map.Invalidate();
            };

            _map.PersonClicked += ShowCard;

            // --- Yerleşim: araç çubuğu en üstte, alarm paneli sağda, harita kalan alanda ---
            Controls.Add(toolbar);
            Controls.Add(_alarmPanel);
            Controls.Add(mapHolder);
            toolbar.SendToBack();
            mapHolder.BringToFront();

            // --- Simülasyon ---
            _timer.Tick += (s, e) =>
            {
                var now = DateTime.Now;
                float elapsed = (float)(now - _lastTick).TotalSeconds;
                _lastTick = now;
                _simulation.Tick(elapsed);
            };

            _simulation.Ticked += () =>
            {
                UpdateStats();
                if (_card.Visible)
                    _card.RefreshData();
            };

            UpdateStats();
        }

        private void ShowCard(MonitoredPerson person, Point pointOnMap)
        {
            _map.SelectedPersonId = person.Id;

            // Kart haritanın kapsayıcısına ekli: harita koordinatını kapsayıcı koordinatına çevir
            _card.ShowFor(person, new Point(_map.Left + pointOnMap.X, _map.Top + pointOnMap.Y));
            _map.Invalidate();
        }

        private void OpenCardFor(int personId)
        {
            var person = _simulation.People.FirstOrDefault(p => p.Id == personId);
            var position = _map.GetScreenPosition(personId);
            if (person != null && position.HasValue)
                ShowCard(person, position.Value);
        }

        private void ToggleSimulation()
        {
            if (_timer.Enabled)
            {
                _timer.Stop();
                _simulation.SaveState();   // Durunca konumları kaydet
                _btnSimulation.Text = "▶  Simülasyonu başlat";
            }
            else
            {
                _lastTick = DateTime.Now;
                _timer.Start();
                _btnSimulation.Text = "■  Simülasyonu durdur";
            }
        }

        private void UpdateStats()
        {
            var alarms = _simulation.ActiveAlarms.Where(a => a.Severity >= AlarmSeverity.Warning).ToList();
            int critical = alarms.Count(a => a.Severity == AlarmSeverity.Critical);

            _lblStats.Text = $"İzlenen: {_simulation.People.Count}      Korunan mağdur: {_simulation.Victims.Count}      " +
                             $"Aktif alarm: {alarms.Count}      Kritik: {critical}";
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _timer.Dispose();
            base.Dispose(disposing);
        }
    }
}
