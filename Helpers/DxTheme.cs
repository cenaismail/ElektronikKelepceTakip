using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;

namespace ElektronikKelepceTakip.Helpers
{
    // DevExpress kontrollerini uygulamanın görünümüne uyduran ortak ayarlar.
    // Renklerin çoğunu WXI teması veriyor; burada sadece yazı tipi, boyut ve Türkçe metinler ayarlanıyor.
    public static class DxTheme
    {
        public static readonly Color PrimaryButton = Color.FromArgb(24, 95, 165);
        public static readonly Color PrimaryButtonHover = Color.FromArgb(32, 110, 190);
        public static readonly Color DangerText = Color.FromArgb(240, 149, 149);

        // Araç çubuğu butonu: ikon + yazı. primary: mavi dolgu, danger: kırmızı yazı
        public static SimpleButton Button(string text, char? icon = null, bool primary = false, bool danger = false)
        {
            var button = new SimpleButton
            {
                Text = text,
                Height = 34,
                AutoWidthInLayoutControl = true,
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 0, 8, 0)
            };
            button.Appearance.Font = new Font(primary ? "Segoe UI Semibold" : "Segoe UI", 9.75f);
            button.Appearance.Options.UseFont = true;

            Color textColor = primary ? Color.White : danger ? DangerText : AppColors.PrimaryText;
            if (primary)
            {
                button.Appearance.BackColor = PrimaryButton;
                button.Appearance.ForeColor = Color.White;
                button.Appearance.Options.UseBackColor = true;
                button.Appearance.Options.UseForeColor = true;
                button.AppearanceHovered.BackColor = PrimaryButtonHover;
                button.AppearanceHovered.Options.UseBackColor = true;
            }
            else if (danger)
            {
                button.Appearance.ForeColor = DangerText;
                button.Appearance.Options.UseForeColor = true;
            }

            if (icon.HasValue)
            {
                button.ImageOptions.Image = IconFactory.Glyph(icon.Value, 16, textColor);
                button.ImageOptions.ImageToTextAlignment = ImageAlignToText.LeftCenter;
                button.ImageOptions.ImageToTextIndent = 6;
            }

            // Yazıya göre genişlik: kenar boşluğu + ikon + yazı
            int textWidth = TextRenderer.MeasureText(text, button.Appearance.Font).Width;
            button.Width = textWidth + (icon.HasValue ? 52 : 32);
            return button;
        }

        // Tüm tablolarda ortak GridControl ayarları
        public static void SetupGrid(GridControl grid, GridView view)
        {
            grid.Dock = DockStyle.Fill;
            grid.MainView = view;
            grid.ViewCollection.Add(view);

            // Salt okunur liste: hücre düzenlenmez, tıklanınca satır seçilir
            view.OptionsBehavior.Editable = false;
            view.OptionsSelection.EnableAppearanceFocusedCell = false;
            view.FocusRectStyle = DrawFocusRectStyle.RowFullFocus;
            view.OptionsView.ShowIndicator = false;
            view.OptionsView.EnableAppearanceEvenRow = false;
            view.OptionsView.ShowVerticalLines = DefaultBoolean.False;
            view.RowHeight = 34;
            view.ColumnPanelRowHeight = 36;

            // Arama kutusu her zaman açık, yazdıkça tüm sütunlarda arar
            view.OptionsFind.AlwaysVisible = true;
            view.OptionsFind.FindNullPrompt = "Ara...";
            view.OptionsFind.FindDelay = 200;
            view.OptionsFind.ShowFindButton = false;
            view.OptionsFind.ShowClearButton = true;

            // Gruplama alanı: bir sütun başlığı buraya sürüklenince satırlar gruplanır
            view.OptionsView.ShowGroupPanel = true;
            view.GroupPanelText = "Gruplamak için bir sütun başlığını buraya sürükleyin";
            view.OptionsBehavior.AutoExpandAllGroups = true;

            // Alt bilgi satırı (sayaçlar)
            view.OptionsView.ShowFooter = false;

            view.Appearance.Row.Font = new Font("Segoe UI", 9.75f);
            view.Appearance.Row.Options.UseFont = true;
            view.Appearance.HeaderPanel.Font = new Font("Segoe UI Semibold", 9.5f);
            view.Appearance.HeaderPanel.Options.UseFont = true;
            view.Appearance.GroupRow.Font = new Font("Segoe UI Semibold", 9.75f);
            view.Appearance.GroupRow.ForeColor = AppColors.AccentSoft;
            view.Appearance.GroupRow.Options.UseFont = true;
            view.Appearance.GroupRow.Options.UseForeColor = true;
            view.Appearance.Empty.BackColor = AppColors.PageBack;   // satırların altındaki boş alan
            view.Appearance.Empty.Options.UseBackColor = true;

            view.OptionsMenu.EnableColumnMenu = true;
            view.OptionsCustomization.AllowGroup = true;
            view.OptionsCustomization.AllowSort = true;
            view.OptionsCustomization.AllowFilter = true;
        }

        // Tabloyu gerçek bir Excel (.xlsx) dosyasına aktarır
        public static void ExportToExcel(GridControl grid, string defaultName)
        {
            using var dialog = new SaveFileDialog
            {
                Filter = "Excel dosyası (*.xlsx)|*.xlsx",
                FileName = $"{defaultName}_{DateTime.Now:yyyyMMdd_HHmm}.xlsx"
            };
            if (dialog.ShowDialog() != DialogResult.OK)
                return;

            try
            {
                grid.ExportToXlsx(dialog.FileName);
                if (XtraMessageBox.Show("Excel dosyası oluşturuldu. Şimdi açılsın mı?", "Tamamlandı",
                        MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(dialog.FileName) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show($"Dosya yazılamadı:\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
