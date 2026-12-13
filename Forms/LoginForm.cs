using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using ElektronikKelepceTakip.Core.Entities;
using ElektronikKelepceTakip.Helpers;
using ElektronikKelepceTakip.Services.Auth;

namespace ElektronikKelepceTakip.Forms
{
    public partial class LoginForm : XtraForm
    {
        // ---------- Taslaktaki renkler ----------
        private static readonly Color LeftBack = Color.FromArgb(20, 22, 26);
        private static readonly Color RightBack = Color.FromArgb(27, 29, 34);
        private static readonly Color InputBack = Color.FromArgb(35, 38, 45);
        private static readonly Color InputBorder = Color.FromArgb(58, 61, 69);
        private static readonly Color FocusBorder = Color.FromArgb(55, 138, 221);
        private static readonly Color MissionBack = Color.FromArgb(29, 37, 48);
        private static readonly Color MissionBorder = Color.FromArgb(36, 69, 107);
        private static readonly Color PrimaryText = Color.FromArgb(230, 231, 234);
        private static readonly Color LabelText = Color.FromArgb(196, 199, 206);
        private static readonly Color SecondaryText = Color.FromArgb(167, 171, 181);
        private static readonly Color MutedText = Color.FromArgb(125, 130, 141);
        private static readonly Color LightBlue = Color.FromArgb(181, 212, 244);
        private static readonly Color ButtonBlue = Color.FromArgb(24, 95, 165);
        private static readonly Color ButtonBlueHover = Color.FromArgb(32, 110, 190);
        private static readonly Color ErrorText = Color.FromArgb(240, 149, 149);
        private static readonly Color WarningText = Color.FromArgb(250, 199, 117);

        private const int ContentLeft = 48;
        private const int ContentWidth = 404;

        private readonly AuthService _authService = new();

        private TextEdit txtBadge = null!;
        private ButtonEdit txtPassword = null!;
        private LabelControl lblError = null!;
        private LabelControl lblCapsLock = null!;

        public Officer? LoggedInOfficer { get; private set; }

        public LoginForm()
        {
            InitializeComponent();

            Text = "Elektronik Kelepçe Takip Merkezi · Giriş";
            ClientSize = new Size(800, 480);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            IconOptions.Image = IconFactory.Logo(32);

            var rightPanel = CreatePanel(DockStyle.Fill, RightBack);
            var leftPanel = CreatePanel(DockStyle.Left, LeftBack);
            leftPanel.Width = 300;
            rightPanel.BringToFront();   // Önce sol panel yerleşsin, sağ panel kalan alanı doldursun

            BuildLeftPanel(leftPanel);
            BuildRightPanel(rightPanel);

            Shown += (s, e) => txtBadge.Focus();
        }

        // =====================================================================
        // Sol panel: logo, başlık, amaç kartı, alt bilgi
        // =====================================================================
        private void BuildLeftPanel(PanelControl panel)
        {
            var logo = new PictureBox
            {
                Image = IconFactory.Logo(52),
                Location = new Point(32, 32),
                Size = new Size(52, 52),
                BackColor = LeftBack
            };
            panel.Controls.Add(logo);

            var title = AddLabel(panel, "Elektronik Kelepçe\nTakip Merkezi", 14f, PrimaryText, semibold: true, width: 236);
            var subtitle = AddLabel(panel, "6284 sayılı Kanun kapsamında mağdur koruma ve elektronik izleme sistemi",
                9.75f, SecondaryText, width: 236);

            // Amaç kartı: koyu mavi zemin, mavi kenarlık
            var card = new PanelControl { Left = 32, Width = 236, BorderStyle = BorderStyles.Simple };
            card.Appearance.BackColor = MissionBack;
            card.Appearance.BorderColor = MissionBorder;
            card.Appearance.Options.UseBackColor = true;
            card.Appearance.Options.UseBorderColor = true;
            panel.Controls.Add(card);

            var cardIcon = new PictureBox
            {
                Image = IconFactory.Glyph(IconFactory.HeartFill, 14, LightBlue),
                Location = new Point(12, 15),
                Size = new Size(14, 14),
                BackColor = MissionBack
            };
            card.Controls.Add(cardIcon);

            var cardText = AddLabel(card, "Amacımız olay yaşanmadan müdahale ederek kadına yönelik şiddeti önlemek.",
                9.75f, LightBlue, width: 190);
            cardText.Location = new Point(34, 11);

            var footerLine1 = AddLabel(panel, "Merkez İlçe Emniyet Müdürlüğü", 8.25f, MutedText, icon: IconFactory.Building);
            var footerLine2 = AddLabel(panel, "Tüm veriler kurgusaldır · Sürüm 1.0", 8.25f, MutedText, icon: IconFactory.Info);
            footerLine1.Left = footerLine2.Left = 32;

            // Yazıların gerçek yüksekliği ekran ölçeğine göre değişir.
            // Bu yüzden konumları form yüklendikten sonra, her elemanı bir öncekinin altına dizerek veriyoruz.
            Load += (s, e) =>
            {
                title.Location = new Point(32, logo.Bottom + 16);
                subtitle.Location = new Point(32, title.Bottom + 8);
                card.Top = subtitle.Bottom + 20;
                card.Height = cardText.Bottom + 12;
                footerLine2.Top = panel.Height - footerLine2.Height - 26;
                footerLine1.Top = footerLine2.Top - footerLine1.Height - 4;
            };
        }

        // =====================================================================
        // Sağ panel: giriş formu (dikeyde ortalanmış)
        // =====================================================================
        private void BuildRightPanel(PanelControl panel)
        {
            var heading = AddLabel(panel, "Görevli girişi", 12.75f, PrimaryText, semibold: true);
            var description = AddLabel(panel, "Devam etmek için sicil numaranız ve şifrenizle giriş yapın.",
                9.75f, SecondaryText, width: ContentWidth);

            var lblBadge = AddLabel(panel, "Sicil numarası", 9.75f, LabelText);
            txtBadge = new TextEdit();
            StyleInput(panel, txtBadge, IconFactory.Contact);
            txtBadge.Properties.MaxLength = 10;
            txtBadge.KeyPress += (s, e) =>
            {
                // Sadece rakam ve silme tuşu kabul edilir
                if (!char.IsDigit(e.KeyChar) && !char.IsControl(e.KeyChar))
                    e.Handled = true;
            };

            var lblPassword = AddLabel(panel, "Şifre", 9.75f, LabelText);
            txtPassword = new ButtonEdit();
            StyleInput(panel, txtPassword, IconFactory.Lock);
            txtPassword.Properties.UseSystemPasswordChar = true;

            // Kutunun sağındaki göz ikonu: tıklayınca şifreyi gösterir ya da gizler
            txtPassword.Properties.Buttons.Clear();
            var eyeButton = new EditorButton(ButtonPredefines.Glyph) { ToolTip = "Şifreyi göster" };
            eyeButton.ImageOptions.Image = IconFactory.Glyph(IconFactory.Eye, 16, MutedText);
            txtPassword.Properties.Buttons.Add(eyeButton);
            txtPassword.Properties.ButtonsStyle = BorderStyles.NoBorder;
            txtPassword.ButtonClick += (s, e) =>
            {
                bool isHidden = txtPassword.Properties.UseSystemPasswordChar;
                txtPassword.Properties.UseSystemPasswordChar = !isHidden;
                eyeButton.ImageOptions.Image = IconFactory.Glyph(isHidden ? IconFactory.EyeHidden : IconFactory.Eye, 16, MutedText);
            };
            txtPassword.KeyUp += (s, e) => lblCapsLock.Visible = Control.IsKeyLocked(Keys.CapsLock);

            // "Şifre" yazısıyla aynı satırda, sağda görünen Caps Lock uyarısı
            lblCapsLock = AddLabel(panel, "Caps Lock açık", 8.25f, WarningText);
            lblCapsLock.Visible = false;

            // Hata mesajı için yer ayrılır, böylece mesaj çıkınca diğer elemanlar kaymaz
            lblError = AddLabel(panel, "", 9f, ErrorText, width: ContentWidth);
            lblError.AutoSizeMode = LabelAutoSizeMode.None;
            lblError.Height = 20;

            var btnLogin = new SimpleButton { Text = "Giriş yap", Width = ContentWidth, Height = 42, Left = ContentLeft };
            btnLogin.Appearance.BackColor = ButtonBlue;
            btnLogin.Appearance.ForeColor = Color.White;
            btnLogin.Appearance.Font = new Font("Segoe UI Semibold", 10.5f);
            btnLogin.Appearance.Options.UseBackColor = true;
            btnLogin.Appearance.Options.UseForeColor = true;
            btnLogin.AppearanceHovered.BackColor = ButtonBlueHover;
            btnLogin.AppearanceHovered.ForeColor = Color.White;
            btnLogin.AppearancePressed.BackColor = ButtonBlue;
            btnLogin.AppearancePressed.ForeColor = Color.White;
            btnLogin.ImageOptions.Image = IconFactory.Glyph(IconFactory.SignIn, 16, Color.White);
            btnLogin.ImageOptions.ImageToTextAlignment = ImageAlignToText.LeftCenter;
            btnLogin.ImageOptions.ImageToTextIndent = 8;
            btnLogin.Click += BtnLogin_Click;
            panel.Controls.Add(btnLogin);
            AcceptButton = btnLogin;   // Enter tuşu bu butona basar

            var footer = AddLabel(panel, "Bu sistemde yapılan tüm işlemler kayıt altına alınır.",
                8.25f, MutedText, icon: IconFactory.Shield);

            Load += (s, e) =>
            {
                // Tüm bloğu (başlıktan alt bilgiye kadar) panelde dikey olarak ortala
                StackVertically(panel,
                    (heading, 0), (description, 4),
                    (lblBadge, 24), (txtBadge, 6),
                    (lblPassword, 14), (txtPassword, 6),
                    (lblError, 8), (btnLogin, 8),
                    (footer, 16));

                lblCapsLock.Top = lblPassword.Top + 1;
                lblCapsLock.Left = ContentLeft + ContentWidth - lblCapsLock.Width;
                footer.Left = ContentLeft + (ContentWidth - footer.Width) / 2;   // Yatayda ortala
            };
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
        private PanelControl CreatePanel(DockStyle dock, Color backColor)
        {
            var panel = new PanelControl { Dock = dock, BorderStyle = BorderStyles.NoBorder };
            panel.Appearance.BackColor = backColor;
            panel.Appearance.Options.UseBackColor = true;
            Controls.Add(panel);
            return panel;
        }

        private static void StyleInput(Control parent, TextEdit input, char icon)
        {
            input.Left = ContentLeft;
            input.Width = ContentWidth;
            input.Properties.AutoHeight = false;
            input.Height = 40;
            input.Properties.BorderStyle = BorderStyles.Simple;
            input.Properties.Appearance.BackColor = InputBack;
            input.Properties.Appearance.ForeColor = PrimaryText;
            input.Properties.Appearance.BorderColor = InputBorder;
            input.Properties.Appearance.Font = new Font("Segoe UI", 10.5f);
            input.Properties.AppearanceFocused.BorderColor = FocusBorder;   // Seçiliyken mavi kenarlık
            input.Properties.ContextImageOptions.Image = IconFactory.Glyph(icon, 16, MutedText);
            parent.Controls.Add(input);
        }

        private static LabelControl AddLabel(Control parent, string text, float fontSize, Color color,
            bool semibold = false, int width = 0, char? icon = null)
        {
            var label = new LabelControl { Text = text, Left = ContentLeft };
            label.Appearance.Font = new Font(semibold ? "Segoe UI Semibold" : "Segoe UI", fontSize);
            label.Appearance.ForeColor = color;

            if (width > 0)
            {
                label.AutoSizeMode = LabelAutoSizeMode.Vertical;   // Uzun metin alt satıra geçer
                label.Width = width;
            }

            if (icon.HasValue)
            {
                label.ImageOptions.Image = IconFactory.Glyph(icon.Value, 14, color);
                label.ImageAlignToText = ImageAlignToText.LeftCenter;
                label.Padding = new Padding(0);
            }

            parent.Controls.Add(label);
            return label;
        }

        // Elemanları verilen boşluklarla alt alta dizer ve tüm bloğu dikeyde ortalar
        private static void StackVertically(Control parent, params (Control Control, int GapBefore)[] items)
        {
            int totalHeight = items.Sum(i => i.GapBefore + i.Control.Height);
            int y = (parent.Height - totalHeight) / 2;

            foreach (var (control, gap) in items)
            {
                y += gap;
                control.Top = y;
                y += control.Height;
            }
        }
    }
}