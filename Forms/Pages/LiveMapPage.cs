using ElektronikKelepceTakip.Controls;
using ElektronikKelepceTakip.Core.Enums;
using ElektronikKelepceTakip.Helpers;
using ElektronikKelepceTakip.Services.Simulation;

namespace ElektronikKelepceTakip.Forms.Pages
{
    public class LiveMapPage : PageBase
    {
        private readonly SimulationService _simulation;
        private readonly MapCanvas _map = new() { Dock = DockStyle.Fill };
        private readonly System.Windows.Forms.Timer _timer = new() { Interval = 500 };   // Saniyede 2 tık
        private readonly Button _btnSimulation;
        private readonly Label _lblStats;
        private DateTime _lastTick;

        public override string Title => "Canlı harita";

        public LiveMapPage(SimulationService simulation)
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

            toolbar.Controls.Add(_btnSimulation);
            toolbar.Controls.Add(_lblStats);
            _lblStats.BringToFront();   // Önce buton sola yerleşsin, etiket kalan alanı doldursun

            // --- Harita ---
            var mapHolder = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24, 0, 24, 24), BackColor = AppColors.PageBack };
            mapHolder.Controls.Add(_map);

            Controls.Add(toolbar);
            Controls.Add(mapHolder);
            mapHolder.BringToFront();   // Önce araç çubuğu üste yerleşsin, harita kalan alanı doldursun

            // --- Simülasyon ---
            _timer.Tick += (s, e) =>
            {
                var now = DateTime.Now;
                float elapsed = (float)(now - _lastTick).TotalSeconds;
                _lastTick = now;
                _simulation.Tick(elapsed);
            };
            _simulation.Ticked += UpdateStats;

            // GEÇİCİ TEST: kişiye tıklayınca, tedbir kararı varsa mağduruna doğru yürümeye başlar.
            // Bir sonraki adımda bunun yerine detay kartı açılacak.
            _map.PersonClicked += (person, point) =>
            {
                var order = _simulation.Context.ProtectionOrders.FirstOrDefault(o => o.MonitoredPersonId == person.Id && o.IsActive);
                if (order != null)
                    _simulation.StartApproach(person.Id, order.VictimId);
            };

            UpdateStats();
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
            var alarms = _simulation.ActiveAlarms;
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