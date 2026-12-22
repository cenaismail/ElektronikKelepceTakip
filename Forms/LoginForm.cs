using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using ElektronikKelepceTakip.Core.Entities;
using ElektronikKelepceTakip.Helpers;
using ElektronikKelepceTakip.Services.Auth;

namespace ElektronikKelepceTakip.Forms
{
    // Tam ekran giriş: solda kurum kimliği ve projenin amacı, sağda giriş formu
    public partial class LoginForm : XtraForm
    {
        // ---------- Renkler ----------
        private static readonly Color LeftBack = Color.FromArgb(18, 22, 29);
        private static readonly Color RightBack = Color.FromArgb(24, 26, 31);
        private static readonly Color InputBack = Color.FromArgb(32, 35, 42);
        private static readonly Color InputBorder = Color.FromArgb(58, 61, 69);
        private static readonly Color FocusBorder = Color.FromArgb(55, 138, 221);
        private static readonly Color MissionBack = Color.FromArgb(26, 36, 50);
        private static readonly Color MissionBorder = Color.FromArgb(36, 69, 107);
        private static readonly Color PrimaryText = Color.FromArgb(230, 231, 234);
        private static readonly Color LabelText = Color.FromArgb(196, 199, 206);
        private static readonly Color SecondaryText = Color.FromArgb(167, 171, 181);
        private static readonly Color MutedText = Color.FromArgb(110, 116, 128);
        private static readonly Color LightBlue = Color.FromArgb(181, 212, 244);
        private static readonly Color ErrorText = Color.FromArgb(240, 149, 149);
        private static readonly Color WarningText = Color.FromArgb(250, 199, 117);

        private const int LeftContentWidth = 480;
        private const int FormWidth = 404;

        private readonly AuthService _authService = new();

        private PanelControl _leftPanel = null!;
        private PanelControl _rightPanel = null!;
        private PanelControl _leftContent = null!;
        private PanelControl _rightContent = null!;
        private LabelControl _leftFooter = null!;
        private FlowLayoutPanel _windowButtons = null!;

        private TextEdit txtBadge = null!;
        private ButtonEdit txtPassword = null!;
        private LabelControl lblError = null!;
        private LabelControl lblCapsLock = null!;

        public Officer? LoggedInOfficer { get; private set; }

        public LoginForm()
        {
            InitializeComponent();

            Text = "Elektronik Kelepçe Takip Merkezi · Giriş";
            IconOptions.Image = IconFactory.Logo(32);

            // Tam ekran: kenarlıksız ve ekranı kaplayan pencere (izleme merkezlerindeki gibi)
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            WindowState = FormWindowState.Maximized;
            KeyPreview = true;

            _rightPanel = CreatePanel(this, DockStyle.Fill, RightBack);
            _leftPanel = CreatePanel(this, DockStyle.Left, LeftBack);
            _rightPanel.BringToFront();   // Önce sol panel yerleşsin, sağ panel kalan alanı doldursun

            BuildLeftPanel();
            BuildRightPanel();
            BuildWindowButtons();

            Load += (s, e) => ArrangeLayout();
            Resize += (s, e) => ArrangeLayout();
            Shown += (s, e) => txtBadge.Focus();
        }

        // =====================================================================
        // Sol panel: logo, başlık, amaç kartı, özellikler, alt bilgi
        // =====================================================================
        private void BuildLeftPanel()
        {
            _leftContent = CreatePanel(_leftPanel, DockStyle.None, LeftBack);
            _leftContent.Width = LeftContentWidth;

            var logo = new PictureBox { Image = IconFactory.Logo(72), Size = new Size(72, 72), BackColor = LeftBack };
            _leftContent.Controls.Add(logo);

            var title = AddLabel(_leftContent, "Elektronik Kelepçe\nTakip Merkezi", 26f, PrimaryText, semibold: true, width: LeftContentWidth);
            var subtitle = AddLabel(_leftContent,
                "Bölge tabanlı adli takip sistemi · 6284 sayılı Kanun kapsamında mağdur koruma ve elektronik izleme",
                11.5f, SecondaryText, width: LeftContentWidth - 20);

            // Amaç kartı
            var card = new PanelControl { Width = LeftContentWidth - 20, BorderStyle = BorderStyles.Simple };
            card.Appearance.BackColor = MissionBack;
            card.Appearance.BorderColor = MissionBorder;
            card.Appearance.Options.UseBackColor = true;
            card.Appearance.Options.UseBorderColor = true;
            _leftContent.Controls.Add(card);

            card.Controls.Add(new PictureBox
            {
                Image = IconFactory.Glyph(IconFactory.HeartFill, 18, LightBlue),
                Location = new Point(16, 18),
                Size = new Size(18, 18),
                BackColor = MissionBack
            });
            var cardText = AddLabel(card, "Amacımız olay yaşanmadan müdahale ederek kadına yönelik şiddeti önlemek.",
                11f, LightBlue, width: card.Width - 64);
            cardText.Location = new Point(46, 14);

            // Özellikler
            var features = new[]
            {
                AddLabel(_leftContent, "Canlı konum, yasaklı bölge ve mağdur mesafesi takibi", 10.5f, LabelText, icon: IconFactory.MapPin, iconColor: AppColors.Accent),
                AddLabel(_leftContent, "Kademeli alarm ve mağdura otomatik uyarı mesajı", 10.5f, LabelText, icon: IconFactory.Bell, iconColor: AppColors.Warning),
                AddLabel(_leftContent, "Yapay zekâ destekli risk değerlendirmesi ve PDF raporlar", 10.5f, LabelText, icon: IconFactory.Sparkle, iconColor: AppColors.Victim)
            };

            // Alt bilgi: sol panelin en altında
            _leftFooter = AddLabel(_leftPanel, "Merkez İlçe Emniyet Müdürlüğü  ·  Tüm veriler kurgusaldır  ·  Sürüm 1.0",
                8.75f, MutedText, icon: IconFactory.Building);

            // Yazıların gerçek yüksekliği ekran ölçeğine göre değişir: konumlar form yüklenince verilir
            Load += (s, e) =>
            {
                card.Height = cardText.Bottom + 14;
                var items = new List<(Control, int)>
                {
                    (logo, 0), (title, 24), (subtitle, 12), (card, 28)
                };
                items.Add((features[0], 28));
                items.Add((features[1], 14));
                items.Add((features[2], 14));
                _leftContent.Height = StackVertically(items.ToArray());
            };
        }

        // =====================================================================
        // Sağ panel: giriş formu
        // =====================================================================
        private void BuildRightPanel()
        {
            _rightContent = CreatePanel(_rightPanel, DockStyle.None, RightBack);
            _rightContent.Width = FormWidth;

            var heading = AddLabel(_rightContent, "Görevli girişi", 20f, PrimaryText, semibold: true);
            var description = AddLabel(_rightContent, "Devam etmek için sicil numaranız ve şifrenizle giriş yapın.",
                10.5f, SecondaryText, width: FormWidth);

            var lblBadge = AddLabel(_rightContent, "Sicil numarası", 10f, LabelText);
            txtBadge = new TextEdit();
            StyleInput(_rightContent, txtBadge, IconFactory.Contact);
            txtBadge.Properties.MaxLength = 10;
            txtBadge.KeyPress += (s, e) =>
            {
                // Sadece rakam ve silme tuşu kabul edilir
                if (!char.IsDigit(e.KeyChar) && !char.IsControl(e.KeyChar))
                    e.Handled = true;
            };

            var lblPassword = AddLabel(_rightContent, "Şifre", 10f, LabelText);
            txtPassword = new ButtonEdit();
            StyleInput(_rightContent, txtPassword, IconFactory.Lock);
            txtPassword.Properties.UseSystemPasswordChar = true;

            // Kutunun sağındaki göz ikonu: tıklayınca şifreyi gösterir ya da gizler
            txtPassword.Properties.Buttons.Clear();
            var eyeButton = new EditorButton(ButtonPredefines.Glyph) { ToolTip = "Şifreyi göster" };
            eyeButton.ImageOptions.Image = IconFactory.Glyph(IconFactory.Eye, 16, SecondaryText);
            txtPassword.Properties.Buttons.Add(eyeButton);
            txtPassword.Properties.ButtonsStyle = BorderStyles.NoBorder;
            txtPassword.ButtonClick += (s, e) =>
            {
                bool isHidden = txtPassword.Properties.UseSystemPasswordChar;
                txtPassword.Properties.UseSystemPasswordChar = !isHidden;
                eyeButton.ImageOptions.Image = IconFactory.Glyph(isHidden ? IconFactory.EyeHidden : IconFactory.Eye, 16, SecondaryText);
            };
            txtPassword.KeyUp += (s, e) => lblCapsLock.Visible = Control.IsKeyLocked(Keys.CapsLock);

            // "Şifre" yazısıyla aynı satırda, sağda görünen Caps Lock uyarısı
            lblCapsLock = AddLabel(_rightContent, "Caps Lock açık", 8.75f, WarningText);
            lblCapsLock.Visible = false;

            // Hata mesajı için yer ayrılır, böylece mesaj çıkınca diğer elemanlar kaymaz
            lblError = AddLabel(_rightContent, "", 9.5f, ErrorText, width: FormWidth);
            lblError.AutoSizeMode = LabelAutoSizeMode.None;
            lblError.Height = 22;

            var btnLogin = DxTheme.Button("Giriş yap", IconFactory.SignIn, primary: true);
            btnLogin.Width = FormWidth;
            btnLogin.Height = 46;
            btnLogin.Appearance.Font = new Font("Segoe UI Semibold", 11f);
            btnLogin.Click += BtnLogin_Click;
            _rightContent.Controls.Add(btnLogin);
            AcceptButton = btnLogin;   // Enter tuşu bu butona basar

            var footer = AddLabel(_rightContent, "Bu sistemde yapılan tüm işlemler kayıt altına alınır.",
                8.75f, MutedText, icon: IconFactory.Shield);

            Load += (s, e) =>
            {
                _rightContent.Height = StackVertically(
                    (heading, 0), (description, 6),
                    (lblBadge, 32), (txtBadge, 8),
                    (lblPassword, 18), (txtPassword, 8),
                    (lblError, 10), (btnLogin, 8),
                    (footer, 22));

                lblCapsLock.Top = lblPassword.Top + 1;
                lblCapsLock.Left = FormWidth - lblCapsLock.Width;
                footer.Left = (FormWidth - footer.Width) / 2;   // Yatayda ortala
            };
        }

        // Kenarlıksız pencere: sağ üstte simge durumuna küçültme ve kapatma butonları
        private void BuildWindowButtons()
        {
            _windowButtons = new FlowLayoutPanel
            {
                Size = new Size(92, 36),   // iki buton × 46 piksel
                BackColor = RightBack,
                WrapContents = false,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };

            var btnMinimize = WindowButton(IconFactory.Minimize, "Simge durumuna küçült");
            btnMinimize.Click += (s, e) => WindowState = FormWindowState.Minimized;

            var btnClose = WindowButton(IconFactory.Close, "Kapat");
            btnClose.Click += (s, e) => Close();

            _windowButtons.Controls.AddRange(new Control[] { btnMinimize, btnClose });
            _rightPanel.Controls.Add(_windowButtons);
        }

        private static SimpleButton WindowButton(char icon, string tooltip)
        {
            var button = new SimpleButton
            {
                Size = new Size(46, 36),
                Margin = new Padding(0),
                ToolTip = tooltip,
                PaintStyle = DevExpress.XtraEditors.Controls.PaintStyles.Light,
                Cursor = Cursors.Hand
            };
            button.ImageOptions.Image = IconFactory.Glyph(icon, 12, SecondaryText);
            button.ImageOptions.Location = ImageLocation.MiddleCenter;
            return button;
        }

        // Pencere boyutu değişince içerikleri yeniden ortala
        private void ArrangeLayout()
        {
            if (WindowState == FormWindowState.Minimized)
                return;

            _leftPanel.Width = (int)(ClientSize.Width * 0.55);

            int leftMargin = Math.Max(48, (_leftPanel.Width - LeftContentWidth) / 2);
            _leftContent.Location = new Point(leftMargin, Math.Max(40, (_leftPanel.Height - _leftContent.Height) / 2));
            _leftFooter.Location = new Point(leftMargin, _leftPanel.Height - _leftFooter.Height - 32);

            _rightContent.Location = new Point(
                (_rightPanel.Width - FormWidth) / 2,
                Math.Max(40, (_rightPanel.Height - _rightContent.Height) / 2));

            _windowButtons.Location = new Point(_rightPanel.Width - _windowButtons.Width, 0);
            _windowButtons.BringToFront();
        }

        // =====================================================================
        // Giriş işlemi
        // =====================================================================
        private void BtnLogin_Click(object? sender, EventArgs e)
        {
            lblError.Text = string.Empty;

            // Girdi doğrulama
            if (string.IsNullOrWhiteSpace(txtBadge.Text) || string.IsNullOrEmpty(txtPassword.Text))
            {
                lblError.Text = "Sicil numarası ve şifre boş bırakılamaz.";
                return;
            }

            try
            {
                var result = _authService.Login(txtBadge.Text.Trim(), txtPassword.Text);

                if (!result.Success)
                {
                    lblError.Text = result.ErrorMessage;
                    txtPassword.Text = string.Empty;
                    txtPassword.Focus();
                    return;
                }

                LoggedInOfficer = result.Officer;
                DialogResult = DialogResult.OK;   // Formu "başarılı" sonucuyla kapatır
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show($"Giriş sırasında bir hata oluştu:\n{ex.Message}", "Hata",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // =====================================================================
        // Yardımcı metotlar
        // =====================================================================
        private static PanelControl CreatePanel(Control parent, DockStyle dock, Color backColor)
        {
            var panel = new PanelControl { Dock = dock, BorderStyle = BorderStyles.NoBorder };
            panel.Appearance.BackColor = backColor;
            panel.Appearance.Options.UseBackColor = true;
            parent.Controls.Add(panel);
            return panel;
        }

        private static void StyleInput(Control parent, TextEdit input, char icon)
        {
            input.Width = FormWidth;
            input.Properties.AutoHeight = false;
            input.Height = 44;
            input.Properties.BorderStyle = BorderStyles.Simple;
            input.Properties.Appearance.BackColor = InputBack;
            input.Properties.Appearance.ForeColor = PrimaryText;
            input.Properties.Appearance.BorderColor = InputBorder;
            input.Properties.Appearance.Font = new Font("Segoe UI", 11f);
            input.Properties.AppearanceFocused.BorderColor = FocusBorder;   // Seçiliyken mavi kenarlık
            input.Properties.ContextImageOptions.Image = IconFactory.Glyph(icon, 16, MutedText);
            parent.Controls.Add(input);
        }

        private static LabelControl AddLabel(Control parent, string text, float fontSize, Color color,
            bool semibold = false, int width = 0, char? icon = null, Color? iconColor = null)
        {
            var label = new LabelControl { Text = text };
            label.Appearance.Font = new Font(semibold ? "Segoe UI Semibold" : "Segoe UI", fontSize);
            label.Appearance.ForeColor = color;

            if (width > 0)
            {
                label.AutoSizeMode = LabelAutoSizeMode.Vertical;   // Uzun metin alt satıra geçer
                label.Width = width;
            }

            if (icon.HasValue)
            {
                label.ImageOptions.Image = IconFactory.Glyph(icon.Value, 18, iconColor ?? color);
                label.ImageAlignToText = ImageAlignToText.LeftCenter;
                label.Padding = new Padding(0);
                label.IndentBetweenImageAndText = 10;
            }

            parent.Controls.Add(label);
            return label;
        }

        // Elemanları verilen boşluklarla alt alta dizer; toplam yüksekliği döndürür
        private static int StackVertically(params (Control Control, int GapBefore)[] items)
        {
            int y = 0;
            foreach (var (control, gap) in items)
            {
                y += gap;
                control.Location = new Point(0, y);
                y += control.Height;
            }
            return y;
        }
    }
}
