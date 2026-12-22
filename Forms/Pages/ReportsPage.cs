using System.Diagnostics;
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
    // Raporlar: dönem raporu ve kişi risk raporunu PDF olarak üretir
    public class ReportsPage : PageBase
    {
        private readonly Officer _officer;
        private readonly IRiskAssessmentService _riskService;
        private readonly ReportService _reportService = new();

        // Dönem raporu
        private readonly ComboBox _cmbRange = new();
        private readonly DateTimePicker _dtFrom = new();
        private readonly DateTimePicker _dtTo = new();
        private readonly Button _btnPeriod;

        // Kişi raporu
        private readonly ComboBox _cmbPerson = new();
        private readonly CheckBox _chkAi = new();
        private readonly Button _btnPerson;

        private readonly Label _lblStatus = new();

        public override string Title => "Raporlar";

        public ReportsPage(Officer officer, IRiskAssessmentService riskService)
        {
            _officer = officer;
            _riskService = riskService;

            var cards = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 400,
                Padding = new Padding(24, 16, 24, 0),
                BackColor = AppColors.PageBack,
                WrapContents = true
            };

            // ---------- Dönem raporu kartı ----------
            var periodCard = CreateCard("Dönem raporu",
                "Seçilen tarih aralığındaki alarmlar, görevli müdahaleleri, mağdura giden mesajlar ve ortalama müdahale süresi.");

            SetupCombo(_cmbRange, "Bugün", "Son 7 gün", "Son 30 gün", "Özel aralık");
            _cmbRange.SelectedIndex = 1;
            _cmbRange.SelectedIndexChanged += (s, e) => ApplyRange();
            AddField(periodCard, "Dönem", _cmbRange, 112);

            SetupDate(_dtFrom);
            SetupDate(_dtTo);
            AddField(periodCard, "Başlangıç", _dtFrom, 170);
            AddField(periodCard, "Bitiş", _dtTo, 228);
            ApplyRange();

            _btnPeriod = CreateButton("PDF oluştur", periodCard);
            _btnPeriod.Click += async (s, e) => await CreatePeriodReportAsync();

            // ---------- Kişi risk raporu kartı ----------
            var personCard = CreateCard("Kişi risk raporu",
                "Bir kişinin bilgileri, koruma tedbiri, risk puanı ve son 30 gündeki alarmları ile müdahaleleri.");

            SetupCombo(_cmbPerson);
            _cmbPerson.DisplayMember = nameof(MonitoredPerson.FullName);
            AddField(personCard, "Kişi", _cmbPerson, 112);

            _chkAi.Text = "Yapay zekâ yorumunu ekle";
            _chkAi.Checked = true;
            _chkAi.AutoSize = true;
            _chkAi.ForeColor = AppColors.PrimaryText;
            _chkAi.Font = new Font("Segoe UI", 10);
            _chkAi.Location = new Point(22, 172);
            personCard.Controls.Add(_chkAi);

            var aiNote = new Label
            {
                Text = "Puanı kod hesaplar; yapay zekâ sadece yorum yazar. İnternet yoksa çevrimdışı yorum kullanılır.",
                ForeColor = AppColors.MutedText,
                Font = new Font("Segoe UI", 8.5f),
                Location = new Point(22, 200),
                Size = new Size(386, 48)
            };
            personCard.Controls.Add(aiNote);

            _btnPerson = CreateButton("PDF oluştur", personCard);
            _btnPerson.Click += async (s, e) => await CreatePersonReportAsync();

            cards.Controls.Add(periodCard);
            cards.Controls.Add(personCard);

            // ---------- Durum satırı ----------
            _lblStatus.Dock = DockStyle.Top;
            _lblStatus.Height = 40;
            _lblStatus.Padding = new Padding(28, 10, 0, 0);
            _lblStatus.ForeColor = AppColors.SecondaryText;
            _lblStatus.Font = new Font("Segoe UI", 9.5f);
            _lblStatus.Text = "Rapor PDF olarak kaydedilir ve otomatik açılır.";

            Controls.Add(_lblStatus);
            Controls.Add(cards);
        }

        // Sayfa her açıldığında kişi listesini yenile (İzlenenler'de eklenen kişi burada da görünsün)
        public override void OnPageShown()
        {
            var selectedId = (_cmbPerson.SelectedItem as MonitoredPerson)?.Id;
            _cmbPerson.Items.Clear();
            foreach (var person in _reportService.GetPeople())
                _cmbPerson.Items.Add(person);

            var again = _cmbPerson.Items.Cast<MonitoredPerson>().FirstOrDefault(p => p.Id == selectedId);
            if (again != null)
                _cmbPerson.SelectedItem = again;
            else if (_cmbPerson.Items.Count > 0)
                _cmbPerson.SelectedIndex = 0;
        }

        // =====================================================================
        // Rapor üretimi
        // =====================================================================
        private async Task CreatePeriodReportAsync()
        {
            if (_dtFrom.Value.Date > _dtTo.Value.Date)
            {
                MessageBox.Show("Başlangıç tarihi bitiş tarihinden sonra olamaz.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string? path = AskPath($"donem_raporu_{_dtFrom.Value:yyyyMMdd}_{_dtTo.Value:yyyyMMdd}.pdf");
            if (path == null)
                return;

            await RunAsync(_btnPeriod, async () =>
            {
                var data = _reportService.BuildPeriodReport(_dtFrom.Value, _dtTo.Value, _officer.FullName);
                await SavePdfAsync(new PeriodReportDocument(data), path);
            });
        }

        private async Task CreatePersonReportAsync()
        {
            if (_cmbPerson.SelectedItem is not MonitoredPerson person)
            {
                MessageBox.Show("Önce bir kişi seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string? path = AskPath($"risk_raporu_{person.FirstName}_{person.LastName}_{DateTime.Now:yyyyMMdd}.pdf".ToLowerInvariant());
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
        private async Task RunAsync(Button button, Func<Task> work)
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
                MessageBox.Show($"Rapor oluşturulamadı:\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }

        private static string? AskPath(string fileName)
        {
            using var dialog = new SaveFileDialog
            {
                Filter = "PDF dosyası (*.pdf)|*.pdf",
                FileName = fileName,
                InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
            };
            return dialog.ShowDialog() == DialogResult.OK ? dialog.FileName : null;
        }

        // Hazır dönem seçenekleri tarihleri doldurur; "Özel aralık"ta tarihler elle seçilir
        private void ApplyRange()
        {
            bool custom = _cmbRange.SelectedIndex == 3;
            _dtFrom.Enabled = custom;
            _dtTo.Enabled = custom;
            if (custom)
                return;

            _dtTo.Value = DateTime.Today;
            _dtFrom.Value = _cmbRange.SelectedIndex switch
            {
                0 => DateTime.Today,
                1 => DateTime.Today.AddDays(-6),
                _ => DateTime.Today.AddDays(-29)
            };
        }

        // =====================================================================
        // Görünüm
        // =====================================================================
        private static Panel CreateCard(string title, string description)
        {
            var card = new Panel
            {
                Size = new Size(430, 360),
                BackColor = AppColors.CardBack,
                Margin = new Padding(0, 0, 20, 20)
            };
            card.Paint += (s, e) =>
            {
                using var pen = new Pen(AppColors.Border);
                e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
            };

            card.Controls.Add(new Label
            {
                Text = title,
                ForeColor = AppColors.PrimaryText,
                Font = new Font("Segoe UI Semibold", 12.5f),
                Location = new Point(20, 18),
                AutoSize = true
            });
            card.Controls.Add(new Label
            {
                Text = description,
                ForeColor = AppColors.SecondaryText,
                Font = new Font("Segoe UI", 9.5f),
                Location = new Point(22, 50),
                Size = new Size(390, 58)
            });
            return card;
        }

        private static void AddField(Panel card, string label, Control input, int top)
        {
            card.Controls.Add(new Label
            {
                Text = label,
                ForeColor = AppColors.MutedText,
                Font = new Font("Segoe UI", 9),
                Location = new Point(22, top),
                AutoSize = true
            });
            input.Location = new Point(22, top + 20);
            input.Width = 386;
            card.Controls.Add(input);
        }

        private static void SetupCombo(ComboBox combo, params string[] items)
        {
            combo.DropDownStyle = ComboBoxStyle.DropDownList;
            combo.FlatStyle = FlatStyle.Flat;
            combo.Font = new Font("Segoe UI", 10);
            combo.BackColor = Color.FromArgb(35, 38, 45);
            combo.ForeColor = AppColors.PrimaryText;
            combo.Items.AddRange(items);
        }

        private static void SetupDate(DateTimePicker picker)
        {
            picker.Format = DateTimePickerFormat.Custom;
            picker.CustomFormat = "dd.MM.yyyy";
            picker.Font = new Font("Segoe UI", 10);
            picker.MaxDate = DateTime.Today.AddDays(1).AddTicks(-1);   // bugünün sonuna kadar
        }

        private static Button CreateButton(string text, Panel card)
        {
            var button = new Button
            {
                Text = text,
                Size = new Size(150, 34),
                Location = new Point(card.Width - 170, card.Height - 52),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(24, 95, 165),
                ForeColor = Color.White,
                Font = new Font("Segoe UI Semibold", 10),
                Cursor = Cursors.Hand
            };
            button.FlatAppearance.BorderSize = 0;
            card.Controls.Add(button);
            return button;
        }
    }
}
