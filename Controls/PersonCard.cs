using System.Drawing.Drawing2D;
using System.Drawing.Text;
using DevExpress.XtraEditors;
using ElektronikKelepceTakip.Core.Entities;
using ElektronikKelepceTakip.Core.Enums;
using ElektronikKelepceTakip.Forms;
using ElektronikKelepceTakip.Helpers;
using ElektronikKelepceTakip.Services.AI;
using ElektronikKelepceTakip.Services.Intervention;
using ElektronikKelepceTakip.Services.Simulation;

namespace ElektronikKelepceTakip.Controls
{
    // Haritada bir kişiye tıklayınca açılan detay kartı.
    // Açıldığı yerde sabit kalır, içindeki bilgiler her tıkta güncellenir, sadece X ile kapanır.
    public class PersonCard : UserControl
    {
        private const int CardWidth = 360;
        private const int CardHeight = 430;
        private const int M = 16;                       // Kenar boşluğu
        private const int InnerWidth = CardWidth - 2 * M;
        private const int KeyWidth = 130;               // "Mağdura mesafe" gibi başlıklar
        private const int ValueX = M + KeyWidth + 4;    // Değer sütunu
        private const int ValueWidth = CardWidth - ValueX - M;
        private const int HalfWidth = (InnerWidth - 8) / 2;

        private readonly SimulationService _simulation;
        private readonly InterventionService _intervention;
        private readonly Officer _officer;
        private readonly IRiskAssessmentService _riskService;

        private MonitoredPerson? _person;

        private readonly PictureBox _avatar;
        private readonly Label _lblName;
        private readonly Label _lblBasis;
        private readonly Label _lblCrime;
        private readonly Label _lblPhone;
        private readonly Label _lblAlert;      // En üstte renkli uyarı şeridi: mağdura mesafe
        private readonly Label _lblStatus;
        private readonly Label _lblBattery;
        private readonly Panel _batteryBar;
        private readonly Label _lblLastAction;

        private readonly SimpleButton _btnDispatch;
        private readonly SimpleButton _btnCallVictim;
        private readonly SimpleButton _btnCallPerson;
        private readonly SimpleButton _btnWarn;
        private readonly SimpleButton _btnTransfer;

        // Kart kapatılınca (harita seçimi kaldırsın)
        public event Action? CardClosed;

        public PersonCard(SimulationService simulation, InterventionService intervention, Officer officer, IRiskAssessmentService riskService)
        {
            _simulation = simulation;
            _intervention = intervention;
            _officer = officer;
            _riskService = riskService;

            Size = new Size(CardWidth, CardHeight);
            BackColor = AppColors.CardBack;
            DoubleBuffered = true;

            // --- Üst kısım: baş harfler, ad, yasal durum, kapatma ---
            _avatar = new PictureBox { Location = new Point(M, 16), Size = new Size(44, 44), BackColor = AppColors.CardBack };
            Controls.Add(_avatar);

            _lblName = AddLabel("", new Rectangle(70, 13, CardWidth - 110, 28), 11.5f, AppColors.PrimaryText, bold: true);
            _lblBasis = AddLabel("", new Rectangle(70, 41, CardWidth - 86, 20), 8.75f, AppColors.SecondaryText);

            var btnClose = AddLabel("✕", new Rectangle(CardWidth - 36, 8, 28, 28), 11f, AppColors.MutedText);
            btnClose.TextAlign = ContentAlignment.MiddleCenter;
            btnClose.AutoEllipsis = false;
            btnClose.Cursor = Cursors.Hand;
            btnClose.Click += (s, e) =>
            {
                Visible = false;
                CardClosed?.Invoke();
            };

            // --- Uyarı şeridi: mağdura mesafe, rengi duruma göre değişir ---
            _lblAlert = AddLabel("", new Rectangle(M, 84, InnerWidth, 30), 9.5f, AppColors.PrimaryText, bold: true);
            _lblAlert.TextAlign = ContentAlignment.MiddleLeft;
            _lblAlert.Padding = new Padding(8, 0, 0, 0);

            // --- Bilgi satırları ---
            _lblCrime = AddRow("Suç türü", 126);
            _lblPhone = AddRow("Telefon", 150);
            _lblStatus = AddRow("Durum", 174);
            _lblStatus.Font = new Font("Segoe UI Semibold", 9f);

            // --- Pil ---
            _lblBattery = AddRow("Pil", 198);
            _batteryBar = new Panel { Location = new Point(M, 222), Size = new Size(InnerWidth, 6), BackColor = AppColors.CardBack };
            _batteryBar.Paint += DrawBatteryBar;
            Controls.Add(_batteryBar);

            // --- Müdahale butonları: en önemlisi en üstte ve geniş ---
            _btnDispatch = AddButton("Ekip yönlendir", IconFactory.MapPin, new Rectangle(M, 242, InnerWidth, 36), primary: true, () =>
                RecordAction(LogType.TeamDispatched, $"{_person!.FullName} için ekip yönlendirildi."));
            _btnCallVictim = AddButton("Mağduru ara", IconFactory.HeartFill, new Rectangle(M, 286, HalfWidth, 32), primary: false, () =>
                RecordAction(LogType.VictimCalled, "Mağdur arandı, güvenli bir yere geçmesi söylendi."));
            _btnCallPerson = AddButton("Kişiyi ara", IconFactory.Contact, new Rectangle(M + HalfWidth + 8, 286, HalfWidth, 32), primary: false, () =>
                RecordAction(LogType.PersonCalled, $"{_person!.FullName} telefonla arandı."));
            _btnWarn = AddButton("İkaz et", IconFactory.Bell, new Rectangle(M, 326, HalfWidth, 32), primary: false, () =>
                RecordAction(LogType.PersonWarned, $"{_person!.FullName} ikaz edildi."));

            // Sadece kişi sorumluluk alanının dışındayken aktif
            _btnTransfer = AddButton("Devret", IconFactory.Building, new Rectangle(M + HalfWidth + 8, 326, HalfWidth, 32), primary: false, TransferPerson);

            // Yapay zekâ destekli risk değerlendirmesi
            var btnRisk = AddButton("Risk değerlendirmesi (yapay zekâ)", IconFactory.Sparkle, new Rectangle(M, 366, InnerWidth, 32), primary: false, OpenRiskAssessment);
            btnRisk.Appearance.ForeColor = AppColors.Victim;
            btnRisk.Appearance.Options.UseForeColor = true;

            _lblLastAction = AddLabel("", new Rectangle(M, 404, InnerWidth, 18), 8.5f, AppColors.Success);
        }

        // =====================================================================
        // Demo senaryoları: haritanın üst çubuğundaki "Demo" menüsü bu metotları çağırır
        // =====================================================================
        public MonitoredPerson? Person => _person;

        public string? RunDemo(DemoAction action)
        {
            if (_person == null)
                return "Önce haritada bir kişi seçin.";
            if (_person.Status != MonitoringStatus.Active)
                return "Devredilen kişide demo senaryosu çalıştırılamaz.";

            var order = ActiveOrder();
            switch (action)
            {
                case DemoAction.Approach:
                    if (order == null) return "Bu kişinin koruma tedbiri yok.";
                    _simulation.StartApproach(_person.Id, order.VictimId);
                    ShowDemoNote("mağdura doğru yürüyor");
                    break;
                case DemoAction.LeaveArea:
                    _simulation.StartLeavingArea(_person.Id);
                    ShowDemoNote("sorumluluk alanının dışına yürüyor");
                    break;
                case DemoAction.Normal:
                    _simulation.StopScenario(_person.Id);
                    ShowDemoNote("normal yürüyüşe döndü");
                    break;
                case DemoAction.ToggleSignal:
                    _simulation.SetSignalLost(_person.Id, !_simulation.IsSignalLost(_person.Id));
                    ShowDemoNote(_simulation.IsSignalLost(_person.Id) ? "sinyali kesildi" : "sinyali geri geldi");
                    break;
                case DemoAction.ToggleTamper:
                    _simulation.SetTampered(_person.Id, !_person.IsTampered);
                    ShowDemoNote(_person.IsTampered ? "kelepçeye müdahale etti" : "kelepçesi onarıldı");
                    break;
                case DemoAction.Panic:
                    if (order == null) return "Bu kişinin koruma tedbiri yok.";
                    _simulation.TriggerPanicButton(order.VictimId);
                    ShowDemoNote("mağdur panik butonuna bastı");
                    break;
            }
            RefreshData();
            return null;
        }

        // =====================================================================
        // Kartı bir kişi için aç
        // =====================================================================
        public void ShowFor(MonitoredPerson person, Point anchor)
        {
            _person = person;

            var oldImage = _avatar.Image;
            _avatar.Image = CreateAvatar($"{person.FirstName[0]}{person.LastName[0]}");
            oldImage?.Dispose();

            _lblLastAction.Text = "";

            // Varsayılan olarak noktanın sağında aç. Sağda yer yoksa solunda.
            var parentSize = Parent?.ClientSize ?? new Size(1000, 800);
            int x = anchor.X + 24;
            if (x + Width > parentSize.Width - 8)
                x = anchor.X - Width - 24;
            x = Math.Max(8, x);

            int y = anchor.Y - Height / 3;
            y = Math.Clamp(y, 8, Math.Max(8, parentSize.Height - Height - 8));

            Location = new Point(x, y);
            RefreshData();
            Visible = true;
            BringToFront();
        }

        // Her tıkta çağrılır: pil, mesafe ve durum canlı güncellenir
        public void RefreshData()
        {
            if (_person == null)
                return;

            var person = _person;
            var worst = WorstAlarm();
            var order = ActiveOrder();
            bool isActive = person.Status == MonitoringStatus.Active;

            _lblName.Text = person.FullName;
            _lblBasis.Text = DisplayText.Of(person.LegalBasis);
            _lblCrime.Text = person.CrimeType?.Name ?? "-";
            _lblPhone.Text = MaskPhone(person.Phone);

            if (order != null)
            {
                float dx = person.X - order.Victim.X;
                float dy = person.Y - order.Victim.Y;
                float distance = MathF.Sqrt(dx * dx + dy * dy);
                int limit = order.MinDistanceMeters;

                _lblAlert.Text = $"Mağdura {distance:0} m  ·  sınır {limit} m";
                (_lblAlert.BackColor, _lblAlert.ForeColor) =
                    distance <= limit ? (Color.FromArgb(80, 19, 19), Color.FromArgb(247, 193, 193))
                    : distance <= limit * 1.5f ? (Color.FromArgb(61, 42, 11), Color.FromArgb(250, 199, 117))
                    : (Color.FromArgb(38, 42, 50), AppColors.SecondaryText);
            }
            else
            {
                _lblAlert.Text = "Koruma tedbiri yok";
                _lblAlert.BackColor = Color.FromArgb(38, 42, 50);
                _lblAlert.ForeColor = AppColors.MutedText;
            }

            if (!isActive)
            {
                _lblStatus.Text = "Komşu birime devredildi";
                _lblStatus.ForeColor = AppColors.MutedText;
            }
            else
            {
                _lblStatus.Text = worst == null ? "Normal" : DisplayText.Of(worst.Type);
                _lblStatus.ForeColor = worst == null ? AppColors.Success : DisplayText.ColorOf(worst.Severity);
            }

            _lblBattery.Text = $"%{person.BatteryLevel}";
            _batteryBar.Invalidate();

            // Devredilen kişide işlem yapılmaz
            foreach (var button in new[] { _btnDispatch, _btnCallPerson, _btnWarn })
                button.Enabled = isActive;

            // 6284 dışındaki kişilerde mağdurla ilgili buton pasif
            _btnCallVictim.Enabled = isActive && order != null;

            // Devir sadece kişi alanın dışındayken
            _btnTransfer.Enabled = isActive && worst?.Type == AlarmType.BoundaryExit;
        }

        // =====================================================================
        // Müdahaleler
        // =====================================================================
        private void RecordAction(LogType type, string note)
        {
            if (_person == null)
                return;

            try
            {
                var worst = WorstAlarm();
                int? alarmId = worst != null && worst.Id > 0 ? worst.Id : null;
                _intervention.Record(_officer, type, _person.Id, alarmId, note);

                // Ekip yönlendirilince panik alarmı kapanır
                if (type == LogType.TeamDispatched)
                {
                    var panicAlarms = _simulation.ActiveAlarms
                        .Where(a => a.MonitoredPersonId == _person.Id && a.Type == AlarmType.PanicButton)
                        .ToList();
                    foreach (var panic in panicAlarms)
                        _simulation.ResolveManualAlarm(panic);
                }

                _lblLastAction.ForeColor = AppColors.Success;
                _lblLastAction.Text = $"✓ {DisplayText.Of(type)} · {DateTime.Now:HH:mm:ss} · kayıt altına alındı";
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show($"İşlem kaydedilemedi:\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void TransferPerson()
        {
            if (_person == null)
                return;

            string unit = _simulation.GetNeighborUnit(_person.Id);
            var answer = XtraMessageBox.Show(
                $"{_person.FullName} sorumluluk alanımızın dışına çıktı.\n\nTakip {unit} birimine devredilsin mi?",
                "Takibi devret", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (answer != DialogResult.Yes)
                return;

            // Önce kaydet (alarm henüz açıkken), sonra devret
            RecordAction(LogType.Transfer, $"{_person.FullName} takibi {unit} birimine devredildi.");
            _simulation.TransferPerson(_person.Id);
            RefreshData();
        }

        private void OpenRiskAssessment()
        {
            if (_person == null)
                return;

            var person = _person;
            try
            {
                // Puanı kod hesaplar, pencere açılınca yapay zekâ yorumlar
                var profile = new RiskProfileBuilder().Build(person, ActiveOrder(), _simulation.ActiveAlarms);

                using var form = new RiskAssessmentForm(person.FullName, profile, _riskService, source =>
                    _intervention.Record(_officer, LogType.RiskAssessed, person.Id, null,
                        $"Risk değerlendirmesi: {profile.Score}/100 · {source}"));

                form.ShowDialog(FindForm());
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show($"Risk değerlendirmesi açılamadı:\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ShowDemoNote(string text)
        {
            _lblLastAction.ForeColor = AppColors.MutedText;
            _lblLastAction.Text = $"Demo: {_person?.FirstName} {text}";
        }

        // =====================================================================
        // Yardımcılar
        // =====================================================================
        private Alarm? WorstAlarm() => _person == null ? null : _simulation.ActiveAlarms
            .Where(a => a.MonitoredPersonId == _person.Id)
            .OrderByDescending(a => a.Severity)
            .FirstOrDefault();

        private ProtectionOrder? ActiveOrder() => _person == null ? null : _simulation.Context.ProtectionOrders
            .FirstOrDefault(o => o.MonitoredPersonId == _person.Id && o.IsActive);

        // "0500 000 00 01" → "0500 *** ** 01": ekrana bakan herkes numarayı görmesin
        private static string MaskPhone(string phone) =>
            phone.Length < 6 ? phone : $"{phone[..4]} *** ** {phone[^2..]}";

        private void DrawBatteryBar(object? sender, PaintEventArgs e)
        {
            int level = _person?.BatteryLevel ?? 0;
            var color = level < 20 ? AppColors.Critical
                : level < 50 ? AppColors.Info
                : AppColors.Success;

            using var back = new SolidBrush(Color.FromArgb(48, 52, 60));
            using var fill = new SolidBrush(color);
            e.Graphics.FillRectangle(back, 0, 0, _batteryBar.Width, _batteryBar.Height);
            e.Graphics.FillRectangle(fill, 0, 0, _batteryBar.Width * level / 100, _batteryBar.Height);
        }

        private static Bitmap CreateAvatar(string initials)
        {
            var bitmap = new Bitmap(44, 44);
            using var g = Graphics.FromImage(bitmap);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            using (var back = new SolidBrush(Color.FromArgb(42, 49, 64)))
                g.FillEllipse(back, 0, 0, 43, 43);

            using var font = new Font("Segoe UI Semibold", 12f);
            using var brush = new SolidBrush(AppColors.AccentSoft);
            using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString(initials, font, brush, new RectangleF(0, 0, 44, 44), format);
            return bitmap;
        }

        // Soluk başlık + değer: bir bilgi satırı
        private Label AddRow(string title, int y)
        {
            AddLabel(title, new Rectangle(M, y, KeyWidth, 20), 9f, AppColors.MutedText);
            return AddLabel("", new Rectangle(ValueX, y, ValueWidth, 20), 9f, AppColors.PrimaryText);
        }

        private Label AddLabel(string text, Rectangle bounds, float fontSize, Color color, bool bold = false)
        {
            var label = new Label
            {
                Text = text,
                Bounds = bounds,
                ForeColor = color,
                BackColor = AppColors.CardBack,
                Font = new Font(bold ? "Segoe UI Semibold" : "Segoe UI", fontSize),
                AutoEllipsis = true
            };
            Controls.Add(label);
            return label;
        }

        private SimpleButton AddButton(string text, char icon, Rectangle bounds, bool primary, Action onClick)
        {
            var button = DxTheme.Button(text, icon, primary);
            button.Bounds = bounds;
            button.Click += (s, e) => onClick();
            Controls.Add(button);
            return button;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            using var border = new Pen(Color.FromArgb(58, 61, 69));
            e.Graphics.DrawRectangle(border, 0, 0, Width - 1, Height - 1);

            using var line = new Pen(AppColors.Border);
            e.Graphics.DrawLine(line, M, 72, Width - M, 72);
        }
    }

    // Haritadaki "Demo" menüsünün seçenekleri
    public enum DemoAction
    {
        Approach,       // Mağdura doğru yürüt
        LeaveArea,      // Sorumluluk alanının dışına yürüt
        Normal,         // Normal yürüyüşe döndür
        ToggleSignal,   // Sinyali kes / aç
        ToggleTamper,   // Kelepçeyi kes / onar
        Panic           // Mağdur panik butonuna bassın
    }
}
