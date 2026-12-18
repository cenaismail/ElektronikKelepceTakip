using ElektronikKelepceTakip.Helpers;
using ElektronikKelepceTakip.Services.AI;

namespace ElektronikKelepceTakip.Forms
{
    // Risk değerlendirmesi penceresi: üstte kodun hesapladığı puan ve etkenler, altta yapay zekânın yorumu
    public class RiskAssessmentForm : Form
    {
        private readonly RiskProfile _profile;
        private readonly IRiskAssessmentService _service;
        private readonly Action<string>? _onCompleted;
        private readonly CancellationTokenSource _cancellation = new();

        private readonly TextBox _txtNarrative;
        private readonly Label _lblSource;

        public RiskAssessmentForm(string personName, RiskProfile profile, IRiskAssessmentService service, Action<string>? onCompleted = null)
        {
            _profile = profile;
            _service = service;
            _onCompleted = onCompleted;

            Text = "Risk değerlendirmesi";
            ClientSize = new Size(600, 760);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = AppColors.PageBack;
            ForeColor = AppColors.PrimaryText;
            Font = new Font("Segoe UI", 9.5f);
            Padding = new Padding(24, 20, 24, 20);

            var (levelText, levelColor) = profile.Level switch
            {
                RiskLevel.High => ("YÜKSEK RİSK", AppColors.Critical),
                RiskLevel.Medium => ("ORTA RİSK", AppColors.Warning),
                _ => ("DÜŞÜK RİSK", AppColors.Success)
            };

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, BackColor = AppColors.PageBack };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            var lblTitle = new Label
            {
                Text = personName,
                AutoSize = true,
                Font = new Font("Segoe UI Semibold", 14f),
                Margin = new Padding(0, 0, 0, 8)
            };

            // Kodun hesapladığı seviye ve puan
            var lblLevel = new Label
            {
                Text = $"{levelText}   ·   {profile.Score} / 100",
                AutoSize = true,
                Font = new Font("Segoe UI Semibold", 11f),
                ForeColor = levelColor,
                BackColor = Color.FromArgb(40, levelColor),
                Padding = new Padding(10, 6, 10, 6),
                Margin = new Padding(0, 0, 0, 14)
            };

            var lblFactorsHeader = CreateHeader("Puanı oluşturan etkenler (sistem tarafından hesaplandı)");
            var lblFactors = new Label
            {
                AutoSize = true,
                MaximumSize = new Size(550, 0),
                ForeColor = AppColors.SecondaryText,
                Margin = new Padding(0, 0, 0, 14),
                Text = profile.Factors.Count == 0
                    ? "• Belirgin bir risk etkeni yok"
                    : string.Join(Environment.NewLine, profile.Factors.Select(f => $"• {f.Description}   (+{f.Points})"))
            };

            var lblAiHeader = CreateHeader("Yapay zekâ değerlendirmesi");
            _txtNarrative = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.None,
                BackColor = AppColors.CardBack,
                ForeColor = AppColors.PrimaryText,
                Font = new Font("Segoe UI", 10f),
                Margin = new Padding(0, 0, 0, 8),
                Text = "Değerlendirme hazırlanıyor..."
            };

            _lblSource = new Label
            {
                AutoSize = true,
                MaximumSize = new Size(530, 0),
                ForeColor = AppColors.MutedText,
                Font = new Font("Segoe UI", 8.5f),
                Margin = new Padding(0, 0, 0, 4)
            };

            var lblDisclaimer = new Label
            {
                Text = "Bu değerlendirme karar destek amaçlıdır. Nihai değerlendirme ve karar görevliye aittir.",
                AutoSize = true,
                MaximumSize = new Size(530, 0),
                ForeColor = AppColors.MutedText,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Italic),
                Margin = new Padding(0, 0, 0, 12)
            };

            var btnClose = new Button
            {
                Text = "Kapat",
                Width = 110,
                Height = 32,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(24, 95, 165),
                ForeColor = Color.White,
                Font = new Font("Segoe UI Semibold", 9.5f),
                Anchor = AnchorStyles.Right,
                DialogResult = DialogResult.OK
            };
            btnClose.FlatAppearance.BorderSize = 0;
            AcceptButton = btnClose;
            CancelButton = btnClose;

            layout.Controls.Add(lblTitle);
            layout.Controls.Add(lblLevel);
            layout.Controls.Add(lblFactorsHeader);
            layout.Controls.Add(lblFactors);
            layout.Controls.Add(lblAiHeader);
            layout.Controls.Add(_txtNarrative);
            layout.Controls.Add(_lblSource);
            layout.Controls.Add(lblDisclaimer);
            layout.Controls.Add(btnClose);

            for (int i = 0; i < layout.Controls.Count; i++)
                layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles[5] = new RowStyle(SizeType.Percent, 100);   // Yapay zekâ metni kalan alanı doldursun

            Controls.Add(layout);

            Shown += async (s, e) => await GenerateAsync();
            FormClosing += (s, e) => _cancellation.Cancel();
        }

        // Yapay zekâ isteği arka planda: pencere donmaz
        private async Task GenerateAsync()
        {
            try
            {
                var result = await _service.GenerateAsync(_profile, _cancellation.Token);
                if (IsDisposed)
                    return;

                _txtNarrative.Text = result.Text.Replace("\r\n", "\n").Replace("\n", Environment.NewLine);
                _lblSource.Text = $"Kaynak: {result.Source}";

                if (result.Warning != null)
                {
                    _lblSource.Text += Environment.NewLine + result.Warning;
                    _lblSource.ForeColor = AppColors.Warning;
                }

                try
                {
                    _onCompleted?.Invoke(result.Source);
                }
                catch
                {
                    // Kayıt yazılamazsa değerlendirmeyi göstermeye devam et
                }
            }
            catch (OperationCanceledException)
            {
                // Pencere kapatıldı
            }
            catch (Exception ex)
            {
                if (!IsDisposed)
                    _txtNarrative.Text = $"Değerlendirme üretilemedi: {ex.Message}";
            }
        }

        private static Label CreateHeader(string text) => new()
        {
            Text = text,
            AutoSize = true,
            ForeColor = AppColors.SecondaryText,
            Font = new Font("Segoe UI Semibold", 9.5f),
            Margin = new Padding(0, 0, 0, 6)
        };

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _cancellation.Dispose();
            base.Dispose(disposing);
        }
    }
}
