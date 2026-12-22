using DevExpress.Utils.Menu;
using DevExpress.XtraEditors;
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
        private readonly SimpleButton _btnSimulation;
        private readonly Label _lblPeople;
        private readonly Label _lblVictims;
        private readonly Label _lblWarnings;
        private readonly Label _lblCritical;
        private DateTime _lastTick;

        public override string Title => "Canlı harita";

        public LiveMapPage(SimulationService simulation, SimulatedSmsService sms, Officer officer, IRiskAssessmentService riskService)
        {
            _simulation = simulation;
            _map.Attach(simulation);

            // --- Üst araç çubuğu: solda butonlar, sağda sayaç rozetleri ---
            var toolbar = new Panel { Dock = DockStyle.Top, Height = 56, Padding = new Padding(24, 10, 24, 8), BackColor = AppColors.PageBack };

            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, BackColor = AppColors.PageBack };

            _btnSimulation = DxTheme.Button("Simülasyonu başlat", IconFactory.Play, primary: true);
            _btnSimulation.Width = 190;
            _btnSimulation.Click += (s, e) => ToggleSimulation();

            var btnReset = DxTheme.Button("Demoyu sıfırla", IconFactory.Refresh);
            btnReset.Click += (s, e) =>
            {
                _simulation.ResetDemo();
                _card!.Visible = false;
                _map.SelectedPersonId = null;
            };

            // Demo menüsü: sunumda olayları istediğin anda tetiklemek için. Seçili kişiye uygulanır.
            var demoMenu = new DXPopupMenu();
            AddDemoItem(demoMenu, "Mağdura yaklaştır", DemoAction.Approach);
            AddDemoItem(demoMenu, "Sorumluluk alanını terk ettir", DemoAction.LeaveArea);
            AddDemoItem(demoMenu, "Normal yürüyüşe döndür", DemoAction.Normal);
            AddDemoItem(demoMenu, "Sinyali kes / aç", DemoAction.ToggleSignal, beginGroup: true);
            AddDemoItem(demoMenu, "Kelepçeyi kes / onar", DemoAction.ToggleTamper);
            AddDemoItem(demoMenu, "Mağdur panik butonuna bassın", DemoAction.Panic, beginGroup: true);

            var btnDemo = new DropDownButton
            {
                Text = "Demo",
                Height = 34,
                Width = 110,
                DropDownControl = demoMenu,
                ActAsDropDown = true,   // Butonun her yerine tıklayınca menü açılsın
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 0, 8, 0)
            };
            btnDemo.Appearance.Font = new Font("Segoe UI", 9.75f);
            btnDemo.ImageOptions.Image = IconFactory.Glyph(IconFactory.Demo, 16, AppColors.PrimaryText);

            buttons.Controls.AddRange(new Control[] { _btnSimulation, btnReset, btnDemo });

            var badges = new FlowLayoutPanel { Dock = DockStyle.Right, AutoSize = true, WrapContents = false, BackColor = AppColors.PageBack };
            _lblPeople = Badge(badges, Color.FromArgb(38, 42, 50), AppColors.PrimaryText);
            _lblVictims = Badge(badges, Color.FromArgb(38, 42, 50), AppColors.Victim);
            _lblWarnings = Badge(badges, Color.FromArgb(61, 42, 11), Color.FromArgb(250, 199, 117));
            _lblCritical = Badge(badges, Color.FromArgb(80, 19, 19), Color.FromArgb(247, 193, 193));

            toolbar.Controls.Add(buttons);
            toolbar.Controls.Add(badges);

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
                _btnSimulation.Text = "Simülasyonu başlat";
                _btnSimulation.ImageOptions.Image = IconFactory.Glyph(IconFactory.Play, 16, Color.White);
            }
            else
            {
                _lastTick = DateTime.Now;
                _timer.Start();
                _btnSimulation.Text = "Simülasyonu durdur";
                _btnSimulation.ImageOptions.Image = IconFactory.Glyph(IconFactory.Pause, 16, Color.White);
            }
        }

        private void UpdateStats()
        {
            var alarms = _simulation.ActiveAlarms.Where(a => a.Severity >= AlarmSeverity.Warning).ToList();
            int critical = alarms.Count(a => a.Severity == AlarmSeverity.Critical);

            _lblPeople.Text = $"İzlenen  {_simulation.People.Count}";
            _lblVictims.Text = $"Korunan mağdur  {_simulation.Victims.Count}";
            _lblWarnings.Text = $"Uyarı  {alarms.Count - critical}";
            _lblCritical.Text = $"Kritik  {critical}";
        }

        // Renkli sayaç rozeti
        private static Label Badge(FlowLayoutPanel parent, Color back, Color fore)
        {
            var label = new Label
            {
                AutoSize = true,
                BackColor = back,
                ForeColor = fore,
                Font = new Font("Segoe UI Semibold", 9.75f),
                Padding = new Padding(10, 6, 10, 6),
                Margin = new Padding(8, 2, 0, 0)
            };
            parent.Controls.Add(label);
            return label;
        }

        private void AddDemoItem(DXPopupMenu menu, string caption, DemoAction action, bool beginGroup = false)
        {
            var item = new DXMenuItem(caption, (s, e) =>
            {
                string? problem = _card.Visible ? _card.RunDemo(action) : "Önce haritada bir kişiye tıklayıp kartını açın.";
                if (problem != null)
                    XtraMessageBox.Show(problem, "Demo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            })
            { BeginGroup = beginGroup };
            menu.Items.Add(item);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _timer.Dispose();
            base.Dispose(disposing);
        }
    }
}
