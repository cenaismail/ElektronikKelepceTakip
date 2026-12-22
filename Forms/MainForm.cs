using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using ElektronikKelepceTakip.Controls;
using ElektronikKelepceTakip.Core.Entities;
using ElektronikKelepceTakip.Core.Enums;
using ElektronikKelepceTakip.Forms.Pages;
using ElektronikKelepceTakip.Helpers;
using ElektronikKelepceTakip.Services.AI;
using ElektronikKelepceTakip.Services.Alarms;
using ElektronikKelepceTakip.Services.Auth;
using ElektronikKelepceTakip.Services.Notifications;
using ElektronikKelepceTakip.Services.Simulation;

namespace ElektronikKelepceTakip.Forms
{
    public class MainForm : XtraForm
    {
        private readonly Officer _officer;
        private readonly SimulationService _simulation;
        private readonly SimulatedSmsService _sms;
        private readonly IRiskAssessmentService _riskService;
        private readonly PanelControl _content;
        private LabelControl _pageTitle = null!;
        private AccordionControl _accordion = null!;
        private AccordionControlElement _mapElement = null!;
        private int _lastCriticalCount = -1;
        // Menü öğesi → o sayfayı oluşturan kod
        private readonly Dictionary<AccordionControlElement, Func<PageBase>> _pageFactories = new();
        // Menü öğesi → daha önce açılmış sayfa (tekrar açılınca baştan oluşturulmasın)
        private readonly Dictionary<AccordionControlElement, PageBase> _openPages = new();

        public MainForm(Officer officer)
        {
            _officer = officer;

            Text = "Elektronik Kelepçe Takip Merkezi";
            IconOptions.Image = IconFactory.Logo(32);
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(1280, 800);
            MinimumSize = new Size(1100, 700);
            WindowState = FormWindowState.Maximized;
            // Simülasyon tüm uygulama için tek: harita, alarm listesi, kayıtlar hepsi bunu kullanacak
            _sms = new SimulatedSmsService();
            _riskService = AiServiceFactory.Create();   // Gemini anahtarı varsa Gemini, yoksa çevrimdışı
            _simulation = new SimulationService(AlarmEngine.CreateDefault(), _sms);
            _simulation.AlarmRaised += ShowAlarmToast;
            _simulation.Load();
            _content = CreatePanel(this, DockStyle.Fill, AppColors.PageBack);
            var topBar = BuildTopBar();
            var sidebar = BuildSidebar(out var firstElement);

            // Yerleşim sırası: önce sol menü tam boy, sonra üst çubuk, kalan alan içerik
            sidebar.SendToBack();
            _content.BringToFront();

            Load += (s, e) => Navigate(firstElement);

            // Sol menüde "Canlı harita"nın yanında kritik alarm sayacı: başka sayfadayken de alarmdan haberin olsun
            _mapElement = firstElement;
            _simulation.Ticked += UpdateMapBadge;
            _simulation.AlarmRaised += _ => UpdateMapBadge();
            FormClosed += (s, e) =>
            {
                _simulation.SaveState();
                LogLogout();
            };
        }

        // ---------- Sol menü ----------
        private PanelControl BuildSidebar(out AccordionControlElement firstElement)
        {
            var sidebar = CreatePanel(this, DockStyle.Left, AppColors.SidebarBack);
            sidebar.Width = 220;

            // Logo ve uygulama adı
            var header = CreatePanel(sidebar, DockStyle.Top, AppColors.SidebarBack);
            header.Height = 64;
            header.Controls.Add(new PictureBox
            {
                Image = IconFactory.Logo(30),
                Location = new Point(18, 17),
                Size = new Size(30, 30),
                BackColor = AppColors.SidebarBack
            });
            var appName = new LabelControl { Text = "EKTM", Location = new Point(58, 21) };
            appName.Appearance.Font = new Font("Segoe UI Semibold", 12);
            appName.Appearance.ForeColor = AppColors.PrimaryText;
            header.Controls.Add(appName);

            // Menü
            var accordion = new AccordionControl
            {
                Dock = DockStyle.Fill,
                ShowFilterControl = ShowFilterControl.Never,
                AllowItemSelection = true
            };
            accordion.Appearance.AccordionControl.BackColor = AppColors.SidebarBack;
            accordion.Appearance.AccordionControl.Options.UseBackColor = true;
            accordion.Appearance.Item.Normal.Font = new Font("Segoe UI", 10);
            accordion.Appearance.Item.Hovered.Font = new Font("Segoe UI", 10);
            accordion.Appearance.Item.Pressed.Font = new Font("Segoe UI", 10);
            accordion.Appearance.Item.Pressed.BackColor = Color.FromArgb(29, 42, 58);
            accordion.Appearance.Item.Pressed.ForeColor = AppColors.AccentSoft;
            accordion.ScrollBarMode = ScrollBarMode.Touch;
            accordion.AllowHtmlText = true;   // Menü yazısında renkli sayaç gösterebilmek için
            // Sayaç eklenince yazı alt satıra kaymasın
            accordion.Appearance.Item.Normal.TextOptions.WordWrap = DevExpress.Utils.WordWrap.NoWrap;
            accordion.Appearance.Item.Hovered.TextOptions.WordWrap = DevExpress.Utils.WordWrap.NoWrap;
            accordion.Appearance.Item.Pressed.TextOptions.WordWrap = DevExpress.Utils.WordWrap.NoWrap;
            sidebar.Controls.Add(accordion);
            accordion.BringToFront();
            _accordion = accordion;
            firstElement = AddMenuItem(accordion, "Canlı harita", IconFactory.MapPin, () => new LiveMapPage(_simulation, _sms, _officer, _riskService));
            AddMenuItem(accordion, "İzlenenler", IconFactory.People, () => new PeoplePage(ReloadSimulation));
            AddMenuItem(accordion, "Mağdurlar", IconFactory.HeartFill, () => new VictimsPage(ReloadSimulation));
            AddMenuItem(accordion, "Tedbir kararları", IconFactory.Document, () => new OrdersPage(ReloadSimulation));
            AddMenuItem(accordion, "Bölgeler", IconFactory.Location, () => new ZonesPage(ReloadSimulation));
            AddMenuItem(accordion, "Kayıtlar", IconFactory.List, () => new LogsPage());
            AddMenuItem(accordion, "Raporlar", IconFactory.Chart, () => new ReportsPage(_officer, _riskService));

            accordion.ElementClick += (s, e) =>
            {
                if (_pageFactories.ContainsKey(e.Element))
                    Navigate(e.Element);
            };

            return sidebar;
        }

        private AccordionControlElement AddMenuItem(AccordionControl accordion, string text, char icon, Func<PageBase> createPage)
        {
            var element = new AccordionControlElement(ElementStyle.Item) { Text = text };
            element.ImageOptions.Image = IconFactory.Glyph(icon, 18, AppColors.SecondaryText);
            accordion.Elements.Add(element);
            _pageFactories[element] = createPage;
            return element;
        }

        // ---------- Üst çubuk ----------
        private PanelControl BuildTopBar()
        {
            var topBar = CreatePanel(this, DockStyle.Top, AppColors.PageBack);
            topBar.Height = 56;

            _pageTitle = new LabelControl { Location = new Point(24, 16) };
            _pageTitle.Appearance.Font = new Font("Segoe UI Semibold", 13);
            _pageTitle.Appearance.ForeColor = AppColors.PrimaryText;
            topBar.Controls.Add(_pageTitle);

            // Sağ tarafta giriş yapan görevli
            var officerLabel = new LabelControl
            {
                Text = _officer.FullName,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            officerLabel.Appearance.Font = new Font("Segoe UI", 10);
            officerLabel.Appearance.ForeColor = AppColors.SecondaryText;
            officerLabel.ImageOptions.Image = IconFactory.Glyph(IconFactory.Contact, 16, AppColors.AccentSoft);
            officerLabel.ImageAlignToText = ImageAlignToText.LeftCenter;
            topBar.Controls.Add(officerLabel);

            // Pencere boyutu değişince sağa yaslı kalsın
            void PlaceOfficerLabel() => officerLabel.Location = new Point(topBar.Width - officerLabel.Width - 24, 18);
            topBar.Resize += (s, e) => PlaceOfficerLabel();
            officerLabel.SizeChanged += (s, e) => PlaceOfficerLabel();

            return topBar;
        }

        // ---------- Sayfa geçişi ----------
        private void UpdateMapBadge()
        {
            int critical = _simulation.ActiveAlarms.Count(a => a.Severity == AlarmSeverity.Critical);
            if (critical == _lastCriticalCount)
                return;   // Değişmediyse menüyü boşuna yeniden çizme

            _lastCriticalCount = critical;
            _mapElement.Text = critical == 0
                ? "Canlı harita"
                : $"Canlı harita  <color=226,75,74><b>●{critical}</b></color>";
        }

        private void Navigate(AccordionControlElement element)
        {
            if (!_openPages.TryGetValue(element, out var page))
            {
                page = _pageFactories[element]();   // Sayfayı ilk kez oluştur
                page.Dock = DockStyle.Fill;
                _openPages[element] = page;
                _content.Controls.Add(page);
            }
            _accordion.SelectedElement = element;   // Menüde ilgili öğeyi seçili göster
            page.BringToFront();
            _pageTitle.Text = page.Title;   // Çok biçimlilik: her sayfa kendi başlığını verir
            page.OnPageShown();
        }

        // Uyarı ve kritik alarmlarda ekranın köşesinde bildirim, kritiklerde ses
        private void ShowAlarmToast(Alarm alarm)
        {
            if (alarm.Severity < AlarmSeverity.Warning)
                return;

            ToastForm.ShowToast(this, DisplayText.Of(alarm.Type), alarm.Message, DisplayText.ColorOf(alarm.Severity));

            if (alarm.Severity == AlarmSeverity.Critical)
                AlarmSound.Play();
        }

        // Bir kayıt eklenince, düzenlenince ya da silinince harita yeni verilerle çalışsın
        private void ReloadSimulation() => _simulation.Load();

        private void LogLogout()
        {
            try
            {
                new AuthService().Logout(_officer);
            }
            catch
            {
                // Uygulama kapanırken log yazılamazsa kullanıcıyı rahatsız etmeyelim
            }
        }

        private static PanelControl CreatePanel(Control parent, DockStyle dock, Color backColor)
        {
            var panel = new PanelControl { Dock = dock, BorderStyle = BorderStyles.NoBorder };
            panel.Appearance.BackColor = backColor;
            panel.Appearance.Options.UseBackColor = true;
            parent.Controls.Add(panel);
            return panel;
        }
    }
}