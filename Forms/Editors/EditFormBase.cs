using ElektronikKelepceTakip.Helpers;

namespace ElektronikKelepceTakip.Forms.Editors
{
    // Tüm düzenleme pencerelerinin ortak atası: alanları alt alta dizer; Kaydet, İptal ve hata mesajı burada.
    public abstract class EditFormBase : Form
    {
        private const int FieldWidth = 300;

        private readonly TableLayoutPanel _fields;
        private readonly Label _lblError;

        protected EditFormBase(string title)
        {
            Text = title;
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            BackColor = AppColors.PageBack;
            ForeColor = AppColors.PrimaryText;
            Font = new Font("Segoe UI", 9.75f);
            Padding = new Padding(24, 20, 24, 20);

            var root = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoSize = true,
                BackColor = AppColors.PageBack
            };

            _fields = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, BackColor = AppColors.PageBack };
            _fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
            _fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, FieldWidth + 6));

            _lblError = new Label
            {
                AutoSize = true,
                MaximumSize = new Size(450, 0),
                ForeColor = Color.FromArgb(240, 149, 149),
                Margin = new Padding(0, 10, 0, 0),
                Visible = false
            };

            var buttons = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.RightToLeft,
                Width = 150 + FieldWidth + 6,
                Height = 44,
                Padding = new Padding(0, 12, 0, 0),
                BackColor = AppColors.PageBack
            };

            var btnSave = Theme.CreateButton("Kaydet", 110, primary: true);
            btnSave.Margin = new Padding(0);
            btnSave.Click += (s, e) => Save();

            var btnCancel = Theme.CreateButton("İptal", 90, primary: false);
            btnCancel.DialogResult = DialogResult.Cancel;

            buttons.Controls.Add(btnSave);
            buttons.Controls.Add(btnCancel);
            AcceptButton = btnSave;
            CancelButton = btnCancel;

            root.Controls.Add(_fields);
            root.Controls.Add(_lblError);
            root.Controls.Add(buttons);
            Controls.Add(root);
        }

        // Alt sınıf: alanlardaki değerleri nesneye aktarır. Bir sorun varsa false döner ve hatayı yazar.
        protected abstract bool TryApply(out string? error);

        // Bir etiket ve bir giriş kutusunu yeni bir satır olarak ekler (generic metot: hangi kontrol verilirse onu döndürür)
        protected TControl AddField<TControl>(string label, TControl control) where TControl : Control
        {
            var lbl = new Label
            {
                Text = label,
                AutoSize = true,
                ForeColor = AppColors.SecondaryText,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 6, 12, 6)
            };

            Theme.StyleInput(control);
            control.Width = FieldWidth;
            control.Margin = new Padding(0, 4, 0, 4);

            _fields.Controls.Add(lbl);
            _fields.Controls.Add(control);
            return control;
        }

        protected static NumericUpDown Number(decimal min, decimal max, decimal value, decimal increment = 1) => new()
        {
            Minimum = min,
            Maximum = max,
            Value = Math.Clamp(value, min, max),
            Increment = increment
        };

        // "TC kimlik numarası ... (Parameter 'TcNo')" → sadece Türkçe kısmı
        protected static string CleanMessage(ArgumentException ex) => ex.Message.Split(" (Parameter")[0];

        private void Save()
        {
            if (TryApply(out string? error))
            {
                DialogResult = DialogResult.OK;
                return;
            }

            _lblError.Text = error ?? "Lütfen alanları kontrol edin.";
            _lblError.Visible = true;
        }
    }
}
