using System.IO;
using System.Text;
using ElektronikKelepceTakip.Core.Enums;
using ElektronikKelepceTakip.Helpers;
using ElektronikKelepceTakip.Services.Timeline;

namespace ElektronikKelepceTakip.Forms.Pages
{
    // Kayıtlar: alarmlar, müdahaleler, mağdura giden mesajlar ve oturumlar tek bir zaman çizelgesinde
    public class LogsPage : PageBase
    {
        private readonly TimelineService _timelineService = new();
        private readonly DataGridView _grid = new();
        private readonly ComboBox _cmbCategory = new();
        private readonly ComboBox _cmbRange = new();
        private readonly TextBox _txtSearch = new();
        private readonly Label _lblCount = new();

        private List<TimelineItem> _allItems = new();
        private List<TimelineItem> _shownItems = new();

        public override string Title => "Kayıtlar";

        public LogsPage()
        {
            // --- Filtre çubuğu ---
            var toolbar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 52,
                Padding = new Padding(24, 10, 24, 6),
                BackColor = AppColors.PageBack,
                WrapContents = false
            };

            SetupCombo(_cmbCategory, 170, "Tüm kayıtlar", "Alarmlar", "Müdahaleler", "Mağdura mesajlar", "Giriş / çıkış");
            SetupCombo(_cmbRange, 130, "Bugün", "Son 7 gün", "Tümü");

            _txtSearch.Width = 220;
            _txtSearch.Font = new Font("Segoe UI", 10);
            _txtSearch.BackColor = Color.FromArgb(35, 38, 45);
            _txtSearch.ForeColor = AppColors.PrimaryText;
            _txtSearch.BorderStyle = BorderStyle.FixedSingle;
            _txtSearch.PlaceholderText = "Kişi, görevli ya da açıklama ara";
            _txtSearch.Margin = new Padding(0, 2, 10, 0);

            var btnRefresh = CreateButton("↻  Yenile", 100, primary: false);
            btnRefresh.Click += (s, e) => LoadData();

            var btnExport = CreateButton("Excel'e aktar", 130, primary: true);
            btnExport.Click += (s, e) => ExportToCsv();

            _lblCount.AutoSize = true;
            _lblCount.ForeColor = AppColors.MutedText;
            _lblCount.Font = new Font("Segoe UI", 9.5f);
            _lblCount.Margin = new Padding(6, 7, 0, 0);

            toolbar.Controls.AddRange(new Control[] { _cmbCategory, _cmbRange, _txtSearch, btnRefresh, btnExport, _lblCount });

            // Filtre değişince: kategori ve arama bellekte, tarih aralığı veritabanından
            _cmbCategory.SelectedIndexChanged += (s, e) => ApplyFilter();
            _txtSearch.TextChanged += (s, e) => ApplyFilter();
            _cmbRange.SelectedIndexChanged += (s, e) => LoadData();

            // --- Tablo ---
            var gridHolder = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24, 6, 24, 24), BackColor = AppColors.PageBack };
            SetupGrid();
            gridHolder.Controls.Add(_grid);

            Controls.Add(toolbar);
            Controls.Add(gridHolder);
            gridHolder.BringToFront();
        }

        // Sayfa her açıldığında kayıtları yenile (PageBase'deki sanal metodu eziyoruz)
        public override void OnPageShown() => LoadData();

        // =====================================================================
        // Veri
        // =====================================================================
        private void LoadData()
        {
            try
            {
                DateTime? from = _cmbRange.SelectedIndex switch
                {
                    0 => DateTime.Today,
                    1 => DateTime.Today.AddDays(-7),
                    _ => null
                };

                _allItems = _timelineService.GetTimeline(from);
                ApplyFilter();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Kayıtlar yüklenemedi:\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ApplyFilter()
        {
            TimelineCategory? category = _cmbCategory.SelectedIndex switch
            {
                1 => TimelineCategory.Alarm,
                2 => TimelineCategory.Intervention,
                3 => TimelineCategory.Notification,
                4 => TimelineCategory.Session,
                _ => null
            };
            string search = _txtSearch.Text.Trim();

            _shownItems = _allItems
                .Where(i => category == null || i.Category == category)
                .Where(i => search.Length == 0
                    || i.PersonName.Contains(search, StringComparison.CurrentCultureIgnoreCase)
                    || i.OfficerName.Contains(search, StringComparison.CurrentCultureIgnoreCase)
                    || i.Detail.Contains(search, StringComparison.CurrentCultureIgnoreCase))
                .ToList();

            _grid.SuspendLayout();
            _grid.Rows.Clear();
            foreach (var item in _shownItems)
            {
                int row = _grid.Rows.Add(item.Time.ToString("dd.MM HH:mm:ss"), TypeText(item), item.PersonName, item.OfficerName, item.Detail);
                _grid.Rows[row].Cells[1].Style.ForeColor = TypeColor(item);
            }
            _grid.ResumeLayout();

            _lblCount.Text = $"{_shownItems.Count} kayıt";
        }

        // =====================================================================
        // Excel'e aktarma (CSV: Excel doğrudan açar)
        // =====================================================================
        private void ExportToCsv()
        {
            if (_shownItems.Count == 0)
            {
                MessageBox.Show("Aktarılacak kayıt yok.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using var dialog = new SaveFileDialog
            {
                Filter = "CSV dosyası (*.csv)|*.csv",
                FileName = $"kayitlar_{DateTime.Now:yyyyMMdd_HHmm}.csv"
            };
            if (dialog.ShowDialog() != DialogResult.OK)
                return;

            try
            {
                var csv = new StringBuilder();
                csv.AppendLine("Zaman;Tür;Kişi;Görevli;Açıklama");
                foreach (var item in _shownItems)
                    csv.AppendLine(string.Join(";",
                        Escape(item.Time.ToString("dd.MM.yyyy HH:mm:ss")), Escape(TypeText(item)),
                        Escape(item.PersonName), Escape(item.OfficerName), Escape(item.Detail)));

                // Türkçe Excel ayırıcı olarak noktalı virgül kullanır. BOM: Türkçe karakterler bozulmasın.
                File.WriteAllText(dialog.FileName, csv.ToString(), new UTF8Encoding(true));
                MessageBox.Show($"{_shownItems.Count} kayıt aktarıldı.", "Tamamlandı", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Dosya yazılamadı:\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static string Escape(string value) => $"\"{value.Replace("\"", "\"\"")}\"";

        // =====================================================================
        // Görünüm
        // =====================================================================
        private static string TypeText(TimelineItem item) => item.Category switch
        {
            TimelineCategory.Alarm => "Alarm · " + DisplayText.Of(item.AlarmType!.Value),
            _ => DisplayText.Of(item.LogType!.Value)
        };

        private static Color TypeColor(TimelineItem item) => item.Category switch
        {
            TimelineCategory.Alarm => DisplayText.ColorOf(item.Severity ?? AlarmSeverity.Info),
            TimelineCategory.Intervention => AppColors.AccentSoft,
            TimelineCategory.Notification => AppColors.Victim,
            _ => AppColors.MutedText
        };

        private void SetupGrid()
        {
            _grid.Dock = DockStyle.Fill;
            _grid.ReadOnly = true;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.AllowUserToResizeRows = false;
            _grid.RowHeadersVisible = false;
            _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _grid.MultiSelect = false;
            _grid.BorderStyle = BorderStyle.None;
            _grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            _grid.BackgroundColor = AppColors.PageBack;
            _grid.GridColor = AppColors.Border;
            _grid.RowTemplate.Height = 34;
            _grid.ColumnHeadersHeight = 36;
            _grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;

            // Koyu tema: Windows'un varsayılan başlık görünümünü kapat
            _grid.EnableHeadersVisualStyles = false;
            _grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            _grid.ColumnHeadersDefaultCellStyle.BackColor = AppColors.CardBack;
            _grid.ColumnHeadersDefaultCellStyle.ForeColor = AppColors.SecondaryText;
            _grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 9.5f);
            _grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 0, 0, 0);
            _grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = AppColors.CardBack;

            _grid.DefaultCellStyle.BackColor = AppColors.PageBack;
            _grid.DefaultCellStyle.ForeColor = AppColors.PrimaryText;
            _grid.DefaultCellStyle.Font = new Font("Segoe UI", 9.5f);
            _grid.DefaultCellStyle.Padding = new Padding(8, 0, 0, 0);
            _grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(38, 44, 54);
            _grid.DefaultCellStyle.SelectionForeColor = AppColors.PrimaryText;

            _grid.Columns.Add("Time", "Zaman");
            _grid.Columns.Add("Type", "Tür");
            _grid.Columns.Add("Person", "Kişi");
            _grid.Columns.Add("Officer", "Görevli");
            _grid.Columns.Add("Detail", "Açıklama");

            _grid.Columns["Time"]!.Width = 130;
            _grid.Columns["Type"]!.Width = 230;
            _grid.Columns["Person"]!.Width = 150;
            _grid.Columns["Officer"]!.Width = 190;
            _grid.Columns["Detail"]!.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;

            foreach (DataGridViewColumn column in _grid.Columns)
                column.SortMode = DataGridViewColumnSortMode.NotSortable;
        }

        private static void SetupCombo(ComboBox combo, int width, params string[] items)
        {
            combo.DropDownStyle = ComboBoxStyle.DropDownList;
            combo.FlatStyle = FlatStyle.Flat;
            combo.Width = width;
            combo.Font = new Font("Segoe UI", 10);
            combo.BackColor = Color.FromArgb(35, 38, 45);
            combo.ForeColor = AppColors.PrimaryText;
            combo.Margin = new Padding(0, 2, 10, 0);
            combo.Items.AddRange(items);
            combo.SelectedIndex = 0;
        }

        private static Button CreateButton(string text, int width, bool primary)
        {
            var button = new Button
            {
                Text = text,
                Width = width,
                Height = 30,
                FlatStyle = FlatStyle.Flat,
                BackColor = primary ? Color.FromArgb(24, 95, 165) : Color.FromArgb(38, 42, 50),
                ForeColor = Color.White,
                Font = new Font(primary ? "Segoe UI Semibold" : "Segoe UI", 9.5f),
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 0, 10, 0)
            };
            button.FlatAppearance.BorderSize = primary ? 0 : 1;
            button.FlatAppearance.BorderColor = Color.FromArgb(58, 61, 69);
            return button;
        }
    }
}
