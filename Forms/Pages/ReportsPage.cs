using System.Diagnostics;
using System.IO;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using ElektronikKelepceTakip.Core.Entities;
using ElektronikKelepceTakip.Helpers;
using ElektronikKelepceTakip.Reports;
using ElektronikKelepceTakip.Services.AI;
using ElektronikKelepceTakip.Services.Reports;
using QuestPDF.Fluent;
// QuestPDF.Infrastructure'ı bütünüyle eklemiyoruz: onda da Size ve Color var, Windows'unkilerle karışır.
using IDocument = QuestPDF.Infrastructure.IDocument;

namespace ElektronikKelepceTakip.Forms.Pages
{
    // Raporlar: dönem raporu ve kişi risk raporunu PDF olarak üretir, son raporları listeler
    public class ReportsPage : PageBase
    {
        // Raporların varsayılan klasörü: Belgeler\EKTM Raporlar
        private static readonly string ReportFolder =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "EKTM Raporlar");

        private readonly Officer _officer;
        private readonly IRiskAssessmentService _riskService;
        private readonly ReportService _reportService = new();

        // Dönem raporu
        private readonly CheckButton[] _rangeButtons;
        private readonly DateEdit _dtFrom = new();
        private readonly DateEdit _dtTo = new();
        private readonly SimpleButton _btnPeriod;

        // Kişi raporu
        private readonly ComboBoxEdit _cmbPerson = new();
        private readonly CheckEdit _chkAi = new();
        private readonly SimpleButton _btnPerson;

        // Son raporlar
        private readonly ListBoxControl _lstRecent = new();
        private readonly LabelControl _lblStatus = new();

        public override string Title => "Raporlar";

        // Kişi listesinde görünen seçenek: "Kemal Aksoy · Yüksek risk"
        private record PersonOption(MonitoredPerson Person, string Text)
        {
            public override string ToString() => Text;
        }

        public ReportsPage(Officer officer, IRiskAssessmentService riskService)
        {
            _officer = officer;
            _riskService = riskService;

            var cards = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 372,
                Padding = new Padding(24, 16, 24, 0),
                BackColor = AppColors.PageBack,
                WrapContents = true
            };

            // ---------- Dönem raporu kartı ----------
            var periodCard = CreateCard("Dönem raporu", IconFactory.Chart, AppColors.Accent,
                "Seçilen tarih aralığındaki alarmlar, görevli müdahaleleri, mağdura giden mesajlar ve ortalama müdahale süresi.");

            // Tek tıklık dönem butonları: aynı gruptaki CheckButton'lardan sadece biri basılı kalır
            string[] ranges = { "Bugün", "Son 7 gün", "Son 30 gün", "Özel" };
            _rangeButtons = new CheckButton[ranges.Length];
            for (int i = 0; i < ranges.Length; i++)
            {
                var button = new CheckButton
                {
                    Text = ranges[i],
                    GroupIndex = 1,
                    Bounds = new Rectangle(22 + i * 98, 120, 92, 32),
                    Cursor = Cursors.Hand
                };
                button.CheckedChanged += (s, e) =>
                {
                    if (((CheckButton)s!).Checked)
                        ApplyRange();
                };
                _rangeButtons[i] = button;
                periodCard.Controls.Add(button);
            }

            SetupDate(_dtFrom);
            SetupDate(_dtTo);
            AddField(periodCard, "Başlangıç", _dtFrom, new Rectangle(22, 186, 186, 32));
            AddField(periodCard, "Bitiş", _dtTo, new Rectangle(220, 186, 188, 32));
            _rangeButtons[1].Checked = true;   // Varsayılan: son 7 gün

            _btnPeriod = CreatePdfButton(periodCard);
            _btnPeriod.Click += async (s, e) => await CreatePeriodReportAsync();

            // ---------- Kişi risk raporu kartı ----------
            var personCard = CreateCard("Kişi risk raporu", IconFactory.People, AppColors.Critical,
                "Bir kişinin bilgileri, koruma tedbiri, risk puanı ve son 30 gündeki alarmları ile müdahaleleri.");

            _cmbPerson.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            AddField(personCard, "Kişi (yanında kodun hesapladığı risk seviyesi)", _cmbPerson, new Rectangle(22, 136, 386, 32));

            _chkAi.Text = "Yapay zekâ yorumunu ekle";
            _chkAi.Checked = true;
            _chkAi.Properties.Appearance.Font = new Font("Segoe UI", 10);
            _chkAi.Bounds = new Rectangle(20, 182, 300, 24);
            personCard.Controls.Add(_chkAi);

            var aiNote = new LabelControl
            {
                Text = "Puanı kod hesaplar; yapay zekâ sadece yorum yazar. İnternet yoksa çevrimdışı yorum kullanılır.",
                AutoSizeMode = LabelAutoSizeMode.Vertical,
                Location = new Point(22, 212),
                Width = 386
            };
            aiNote.Appearance.ForeColor = AppColors.MutedText;
            aiNote.Appearance.Font = new Font("Segoe UI", 8.75f);
            personCard.Controls.Add(aiNote);

            _btnPerson = CreatePdfButton(personCard);
            _btnPerson.Click += async (s, e) => await CreatePersonReportAsync();

            cards.Controls.Add(periodCard);
            cards.Controls.Add(personCard);

            // ---------- Son oluşturulan raporlar ----------
            var recentHeader = new Panel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(26, 12, 24, 0), BackColor = AppColors.PageBack };
            var recentTitle = new LabelControl { Text = "Son oluşturulan raporlar  (çift tıklayınca açılır)", Dock = DockStyle.Left };
            recentTitle.Appearance.Font = new Font("Segoe UI Semibold", 10.5f);
            recentTitle.Appearance.ForeColor = AppColors.SecondaryText;
            var btnFolder = DxTheme.Button("Klasörü aç", IconFactory.Document);
            btnFolder.Dock = DockStyle.Right;
            btnFolder.Click += (s, e) => OpenPath(ReportFolder);
            recentHeader.Controls.Add(recentTitle);
            recentHeader.Controls.Add(btnFolder);

            var recentHolder = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24, 6, 24, 0), BackColor = AppColors.PageBack };
            _lstRecent.Dock = DockStyle.Fill;
            _lstRecent.ItemHeight = 34;
            _lstRecent.Appearance.Font = new Font("Segoe UI", 10);
            _lstRecent.DoubleClick += (s, e) =>
            {
                if (_lstRecent.SelectedItem is RecentReport report)
                    OpenPath(report.Path);
            };
            recentHolder.Controls.Add(_lstRecent);

            // ---------- Durum satırı ----------
            var footer = new Panel { Dock = DockStyle.Bottom, Height = 40, Padding = new Padding(26, 10, 24, 0), BackColor = AppColors.PageBack };
            _lblStatus.Dock = DockStyle.Fill;
            _lblStatus.Appearance.ForeColor = AppColors.MutedText;
            _lblStatus.Appearance.Font = new Font("Segoe UI", 9.5f);
            _lblStatus.Text = $"Raporlar {ReportFolder} klasörüne kaydedilir ve otomatik açılır.";
            footer.Controls.Add(_lblStatus);

            // Yerleşim: kartlar üstte, sonra başlık, en altta durum, kalan alanda liste
            Controls.Add(recentHolder);
            Controls.Add(recentHeader);
            Controls.Add(cards);
            Controls.Add(footer);
        }

        // Sayfa her açıldığında kişi listesini ve son raporları yenile
        public override void OnPageShown()
        {
            LoadPeople();
            LoadRecentReports();
        }

        private void LoadPeople()
        {
            var selectedId = (_cmbPerson.SelectedItem as PersonOption)?.Person.Id;
            _cmbPerson.Properties.Items.Clear();

            try
            {
                foreach (var person in _reportService.GetPeople())
                {
                    // Listede risk seviyesi de görünsün: hangi kişinin raporuna öncelik verileceği belli olsun
                    var data = _reportService.BuildPersonReport(person.Id, _officer.FullName);
                    string level = data.Risk.Level switch
                    {
                        RiskLevel.High => "Yüksek risk",
                        RiskLevel.Medium => "Orta risk",
                        _ => "Düşük risk"
                    };
                    _cmbPerson.Properties.Items.Add(new PersonOption(person, $"{person.FullName}  ·  {level} ({data.Risk.Score})"));
                }
            }
            catch (Exception ex)
            {
                _lblStatus.Text = $"Kişiler yüklenemedi: {ex.Message}";
            }

            var items = _cmbPerson.Properties.Items.Cast<PersonOption>().ToList();
            _cmbPerson.SelectedItem = items.FirstOrDefault(o => o.Person.Id == selectedId) ?? items.FirstOrDefault();
        }

        // =====================================================================
        // Rapor üretimi
        // =====================================================================
        private async Task CreatePeriodReportAsync()
        {
            if (_dtFrom.DateTime.Date > _dtTo.DateTime.Date)
            {
                XtraMessageBox.Show("Başlangıç tarihi bitiş tarihinden sonra olamaz.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string? path = AskPath($"donem_raporu_{_dtFrom.DateTime:yyyyMMdd}_{_dtTo.DateTime:yyyyMMdd}.pdf");
            if (path == null)
                return;

            await RunAsync(_btnPeriod, async () =>
            {
                var data = _reportService.BuildPeriodReport(_dtFrom.DateTime, _dtTo.DateTime, _officer.FullName);
                await SavePdfAsync(new PeriodReportDocument(data), path);
            });
        }

        private async Task CreatePersonReportAsync()
        {
            if (_cmbPerson.SelectedItem is not PersonOption option)
            {
                XtraMessageBox.Show("Önce bir kişi seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var person = option.Person;
            string? path = AskPath(ToFileName($"risk_raporu_{person.FirstName}_{person.LastName}_{DateTime.Now:yyyyMMdd}.pdf"));
            if (path == null)
                return;

            await RunAsync(_btnPerson, async () =>
            {
                var data = _reportService.BuildPersonReport(person.Id, _officer.FullName);

                if (_chkAi.Checked)
                {
                    _lblStatus.Text = $"Yapay zekâ yorumu hazırlanıyor ({_riskService.Name})...";
                    var narrative = await _riskService.GenerateAsync(data.Risk);
                    data = data with { Narrative = narrative };   // record: kopyasını yeni değerle oluştur
                }

                await SavePdfAsync(new PersonReportDocument(data), path);
            });
        }

        // Butonu kilitle, işi yap, hata olursa göster, sonunda butonu aç
        private async Task RunAsync(SimpleButton button, Func<Task> work)
        {
            button.Enabled = false;
            Cursor = Cursors.WaitCursor;
            try
            {
                await work();
            }
            catch (Exception ex)
            {
                _lblStatus.Text = "Rapor oluşturulamadı.";
                XtraMessageBox.Show($"Rapor oluşturulamadı:\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                button.Enabled = true;
                Cursor = Cursors.Default;
            }
        }

        // PDF'i arka planda üret (ekran donmasın), sonra varsayılan PDF okuyucuyla aç
        private async Task SavePdfAsync(IDocument document, string path)
        {
            _lblStatus.Text = "PDF oluşturuluyor...";
            await Task.Run(() => document.GeneratePdf(path));
            _lblStatus.Text = $"Kaydedildi: {path}";
            LoadRecentReports();
            OpenPath(path);
        }

        // Rapor doğrudan rapor klasörüne kaydedilir; aynı adda dosya olmasın diye adın sonuna saat eklenir
        private static string? AskPath(string fileName)
        {
            Directory.CreateDirectory(ReportFolder);
            string name = $"{Path.GetFileNameWithoutExtension(fileName)}_{DateTime.Now:HHmmss}.pdf";
            return Path.Combine(ReportFolder, name);
        }

        // Dosya adında Türkçe karakter ve boşluk olmasın: "Şahin" → "sahin"
        private static string ToFileName(string text)
        {
            var map = new Dictionary<char, char> { ['ç'] = 'c', ['ğ'] = 'g', ['ı'] = 'i', ['ö'] = 'o', ['ş'] = 's', ['ü'] = 'u' };
            return new string(text.ToLower(new System.Globalization.CultureInfo("tr-TR"))
                .Select(c => map.TryGetValue(c, out var r) ? r : c == ' ' ? '_' : c).ToArray());
        }

        // =====================================================================
        // Son raporlar listesi: rapor klasöründeki PDF'ler, en yeni en üstte
        // =====================================================================
        private record RecentReport(string Path, DateTime Time)
        {
            public override string ToString() =>
                $"{System.IO.Path.GetFileName(Path)}      {Time:dd.MM.yyyy HH:mm}";
        }

        private void LoadRecentReports()
        {
            _lstRecent.Items.Clear();
            if (!Directory.Exists(ReportFolder))
                return;

            var files = new DirectoryInfo(ReportFolder).GetFiles("*.pdf")
                .OrderByDescending(f => f.LastWriteTime)
                .Take(10);
            foreach (var file in files)
                _lstRecent.Items.Add(new RecentReport(file.FullName, file.LastWriteTime));
        }

        private static void OpenPath(string path)
        {
            try
            {
                if (!File.Exists(path))
                    Directory.CreateDirectory(path);
                Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show($"Açılamadı:\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Hazır dönem seçenekleri tarihleri doldurur; "Özel"de tarihler elle seçilir
        private void ApplyRange()
        {
            int index = Array.FindIndex(_rangeButtons, b => b.Checked);
            bool custom = index == 3;
            _dtFrom.Enabled = custom;
            _dtTo.Enabled = custom;
            if (custom)
                return;

            _dtTo.DateTime = DateTime.Today;
            _dtFrom.DateTime = index switch
            {
                0 => DateTime.Today,
                1 => DateTime.Today.AddDays(-6),
                _ => DateTime.Today.AddDays(-29)
            };
        }

        // =====================================================================
        // Görünüm
        // =====================================================================
        private static Panel CreateCard(string title, char icon, Color iconColor, string description)
        {
            var card = new Panel
            {
                Size = new Size(430, 340),
                BackColor = AppColors.CardBack,
                Margin = new Padding(0, 0, 20, 20)
            };
            card.Paint += (s, e) =>
            {
                using var pen = new Pen(AppColors.Border);
                e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
            };

            card.Controls.Add(new PictureBox
            {
                Image = IconFactory.Glyph(icon, 22, iconColor),
                Location = new Point(20, 20),
                Size = new Size(22, 22),
                BackColor = AppColors.CardBack
            });

            var lblTitle = new LabelControl { Text = title, Location = new Point(50, 18) };
            lblTitle.Appearance.Font = new Font("Segoe UI Semibold", 12.5f);
            lblTitle.Appearance.ForeColor = AppColors.PrimaryText;
            card.Controls.Add(lblTitle);

            var lblDescription = new LabelControl
            {
                Text = description,
                AutoSizeMode = LabelAutoSizeMode.Vertical,
                Location = new Point(22, 56),
                Width = 386
            };
            lblDescription.Appearance.Font = new Font("Segoe UI", 9.5f);
            lblDescription.Appearance.ForeColor = AppColors.SecondaryText;
            card.Controls.Add(lblDescription);
            return card;
        }

        private static void AddField(Panel card, string label, BaseEdit input, Rectangle bounds)
        {
            var lbl = new LabelControl { Text = label, Location = new Point(bounds.X, bounds.Y - 22) };
            lbl.Appearance.ForeColor = AppColors.MutedText;
            lbl.Appearance.Font = new Font("Segoe UI", 9);
            card.Controls.Add(lbl);

            input.Properties.AutoHeight = false;
            input.Properties.Appearance.Font = new Font("Segoe UI", 10);
            input.Bounds = bounds;
            card.Controls.Add(input);
        }

        private static void SetupDate(DateEdit date)
        {
            date.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime;
            date.Properties.DisplayFormat.FormatString = "dd.MM.yyyy";
            date.Properties.EditFormat.FormatType = DevExpress.Utils.FormatType.DateTime;
            date.Properties.EditFormat.FormatString = "dd.MM.yyyy";
            date.Properties.MaxValue = DateTime.Today;
        }

        private static SimpleButton CreatePdfButton(Panel card)
        {
            var button = DxTheme.Button("PDF oluştur", IconFactory.Document, primary: true);
            button.Width = 150;
            button.Location = new Point(card.Width - button.Width - 20, card.Height - button.Height - 20);
            card.Controls.Add(button);
            return button;
        }
    }
}
