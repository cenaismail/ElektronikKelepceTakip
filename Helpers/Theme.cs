namespace ElektronikKelepceTakip.Helpers
{
    // Standart WinForms kontrollerini koyu temaya uyduran yardımcılar
    public static class Theme
    {
        public static readonly Color InputBack = Color.FromArgb(35, 38, 45);
        public static readonly Color ButtonBack = Color.FromArgb(38, 42, 50);
        public static readonly Color ButtonBorder = Color.FromArgb(58, 61, 69);
        public static readonly Color PrimaryButton = Color.FromArgb(24, 95, 165);

        public static Button CreateButton(string text, int width, bool primary)
        {
            var button = new Button
            {
                Text = text,
                Width = width,
                Height = 30,
                FlatStyle = FlatStyle.Flat,
                BackColor = primary ? PrimaryButton : ButtonBack,
                ForeColor = Color.White,
                Font = new Font(primary ? "Segoe UI Semibold" : "Segoe UI", 9.5f),
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 0, 10, 0)
            };
            button.FlatAppearance.BorderSize = primary ? 0 : 1;
            button.FlatAppearance.BorderColor = ButtonBorder;
            return button;
        }

        public static void StyleInput(Control control)
        {
            control.BackColor = InputBack;
            control.ForeColor = AppColors.PrimaryText;
            control.Font = new Font("Segoe UI", 10f);

            switch (control)
            {
                case TextBox textBox:
                    textBox.BorderStyle = BorderStyle.FixedSingle;
                    break;
                case ComboBox comboBox:
                    comboBox.DropDownStyle = ComboBoxStyle.DropDownList;
                    comboBox.FlatStyle = FlatStyle.Flat;
                    break;
                case NumericUpDown numeric:
                    numeric.BorderStyle = BorderStyle.FixedSingle;
                    break;
                case ListBox listBox:
                    listBox.BorderStyle = BorderStyle.FixedSingle;
                    break;
            }
        }

        public static void StyleGrid(DataGridView grid)
        {
            grid.Dock = DockStyle.Fill;
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.RowHeadersVisible = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.MultiSelect = false;
            grid.BorderStyle = BorderStyle.None;
            grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            grid.BackgroundColor = AppColors.PageBack;
            grid.GridColor = AppColors.Border;
            grid.RowTemplate.Height = 36;
            grid.ColumnHeadersHeight = 38;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;

            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            grid.ColumnHeadersDefaultCellStyle.BackColor = AppColors.CardBack;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = AppColors.SecondaryText;
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 9.5f);
            grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 0, 0, 0);
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = AppColors.CardBack;

            grid.DefaultCellStyle.BackColor = AppColors.PageBack;
            grid.DefaultCellStyle.ForeColor = AppColors.PrimaryText;
            grid.DefaultCellStyle.Font = new Font("Segoe UI", 9.75f);
            grid.DefaultCellStyle.Padding = new Padding(8, 0, 0, 0);
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(38, 44, 54);
            grid.DefaultCellStyle.SelectionForeColor = AppColors.PrimaryText;
        }
    }
}
