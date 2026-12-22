using System.Data;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using ElektronikKelepceTakip.Core.Enums;
using ElektronikKelepceTakip.Helpers;
using ElektronikKelepceTakip.Services.Timeline;

namespace ElektronikKelepceTakip.Forms.Pages
{
    // Kayıtlar: alarmlar, müdahaleler, mağdura giden mesajlar ve oturumlar tek bir zaman çizelgesinde
    public class LogsPage : PageBase
    {
        private const string ItemField = "__Item";

        private readonly TimelineService _timelineService = new();
        private readonly GridControl _grid = new();
        private readonly GridView _view = new();
        private readonly DataTable _table = new();
        private readonly ComboBoxEdit _cmbCategory = new();
        private readonly ComboBoxEdit _cmbRange = new();
        private readonly LabelControl _lblSummary = new();

        private List<TimelineItem> _allItems = new();

        public override string Title => "Kayıtlar";

        public LogsPage()
        {
            // --- Filtre çubuğu ---
            var toolbar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 56,
                Padding = new Padding(24, 12, 24, 6),
                BackColor = AppColors.PageBack,
                WrapContents = false
            };

            SetupCombo(_cmbCategory, 180, "Tüm kayıtlar", "Alarmlar", "Müdahaleler", "Mağdura mesajlar", "Giriş / çıkış");
            SetupCombo(_cmbRange, 140, "Bugün", "Son 7 gün", "Son 30 gün", "Tümü");
            _cmbRange.SelectedIndex = 1;

            var btnRefresh = DxTheme.Button("Yenile", IconFactory.Refresh);
            btnRefresh.Click += (s, e) => LoadData();

            var btnExcel = DxTheme.Button("Excel'e aktar", IconFactory.Download, primary: true);
            btnExcel.Click += (s, e) => DxTheme.ExportToExcel(_grid, "kayitlar");

            toolbar.Controls.AddRange(new Control[] { _cmbCategory, _cmbRange, btnRefresh, btnExcel });

            // Kategori bellekte süzülür, tarih aralığı veritabanından yeniden okunur
            _cmbCategory.SelectedIndexChanged += (s, e) => ShowItems();
            _cmbRange.SelectedIndexChanged += (s, e) => LoadData();

            // --- Tablo ---
            var gridHolder = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24, 6, 24, 0), BackColor = AppColors.PageBack };
            DxTheme.SetupGrid(_grid, _view);
            BuildColumns();
            _grid.DataSource = _table;
            gridHolder.Controls.Add(_grid);

            _view.RowCellStyle += (s, e) =>
            {
                if (e.Column.FieldName is not ("Type" or "Severity"))
                    return;
                if (_view.GetRow(e.RowHandle) is DataRowView row && row[ItemField] is TimelineItem item)
                    e.Appearance.ForeColor = TypeColor(item);
            };
            // Görünen satır sayısı değişince (yükleme, arama, filtre) alt bilgi satırı güncellensin
            _view.RowCountChanged += (s, e) => UpdateSummary();

            // --- Alt bilgi ---
            var footer = new Panel { Dock = DockStyle.Bottom, Height = 40, Padding = new Padding(26, 10, 24, 0), BackColor = AppColors.PageBack };
            _lblSummary.Dock = DockStyle.Fill;
            _lblSummary.Appearance.ForeColor = AppColors.MutedText;
            _lblSummary.Appearance.Font = new Font("Segoe UI", 9.5f);
            footer.Controls.Add(_lblSummary);

            Controls.Add(toolbar);
            Controls.Add(footer);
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
                    1 => DateTime.Today.AddDays(-6),
                    2 => DateTime.Today.AddDays(-29),
                    _ => null
                };

                _allItems = _timelineService.GetTimeline(from);
                ShowItems();
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show($"Kayıtlar yüklenemedi:\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ShowItems()
        {
            TimelineCategory? category = _cmbCategory.SelectedIndex switch
            {
                1 => TimelineCategory.Alarm,
                2 => TimelineCategory.Intervention,
                3 => TimelineCategory.Notification,
                4 => TimelineCategory.Session,
                _ => null
            };

            _grid.BeginUpdate();
            _table.Rows.Clear();
            foreach (var item in _allItems.Where(i => category == null || i.Category == category))
                _table.Rows.Add(item.Time, TypeText(item), SeverityText(item), item.PersonName, item.OfficerName, item.Detail, item);
            _grid.EndUpdate();

            UpdateSummary();
        }

        private void UpdateSummary()
        {
            int total = 0, critical = 0, interventions = 0;
            for (int i = 0; i < _view.DataRowCount; i++)
            {
                if (_view.GetRow(i) is not DataRowView row || row[ItemField] is not TimelineItem item)
                    continue;
                total++;
                if (item.Severity == AlarmSeverity.Critical) critical++;
                if (item.Category == TimelineCategory.Intervention) interventions++;
            }
            _lblSummary.Text = $"{total} kayıt  ·  {critical} kritik alarm  ·  {interventions} müdahale";
        }

        // =====================================================================
        // Görünüm
        // =====================================================================
        private void BuildColumns()
        {
            _table.Columns.Add("Time", typeof(DateTime));
            _table.Columns.Add("Type", typeof(string));
            _table.Columns.Add("Severity", typeof(string));
            _table.Columns.Add("Person", typeof(string));
            _table.Columns.Add("Officer", typeof(string));
            _table.Columns.Add("Detail", typeof(string));
            _table.Columns.Add(ItemField, typeof(object));

            AddColumn("Time", "Zaman", 140);
            AddColumn("Type", "Tür", 210);
            AddColumn("Severity", "Seviye", 80);
            AddColumn("Person", "Kişi", 150);
            AddColumn("Officer", "Görevli", 170);
            AddColumn("Detail", "Açıklama", 400);
            _view.Columns.Add(new GridColumn { FieldName = ItemField, Visible = false, OptionsColumn = { ShowInCustomizationForm = false } });

            var time = _view.Columns["Time"];
            time.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime;
            time.DisplayFormat.FormatString = "dd.MM.yyyy HH:mm:ss";
            time.SortOrder = DevExpress.Data.ColumnSortOrder.Descending;   // En yeni en üstte

            _view.OptionsView.ColumnAutoWidth = true;
        }

        private void AddColumn(string field, string caption, int width) =>
            _view.Columns.Add(new GridColumn { FieldName = field, Caption = caption, Visible = true, VisibleIndex = _view.Columns.Count, Width = width });

        private static string TypeText(TimelineItem item) => item.Category switch
        {
            TimelineCategory.Alarm => "Alarm · " + DisplayText.Of(item.AlarmType!.Value),
            _ => DisplayText.Of(item.LogType!.Value)
        };

        private static string SeverityText(TimelineItem item) => item.Severity switch
        {
            AlarmSeverity.Critical => "Kritik",
            AlarmSeverity.Warning => "Uyarı",
            AlarmSeverity.Info => "Bilgi",
            _ => ""
        };

        private static Color TypeColor(TimelineItem item) => item.Category switch
        {
            TimelineCategory.Alarm => DisplayText.ColorOf(item.Severity ?? AlarmSeverity.Info),
            TimelineCategory.Intervention => AppColors.AccentSoft,
            TimelineCategory.Notification => AppColors.Victim,
            _ => AppColors.MutedText
        };

        private static void SetupCombo(ComboBoxEdit combo, int width, params string[] items)
        {
            combo.Width = width;
            combo.Height = 34;
            combo.Margin = new Padding(0, 0, 8, 0);
            combo.Properties.AutoHeight = false;
            combo.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;   // Sadece listeden seçilir
            combo.Properties.Appearance.Font = new Font("Segoe UI", 10);
            combo.Properties.Items.AddRange(items);
            combo.SelectedIndex = 0;
        }
    }
}
