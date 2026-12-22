using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.DXErrorProvider;
using DevExpress.XtraLayout;
using DevExpress.XtraLayout.Utils;
using ElektronikKelepceTakip.Helpers;

namespace ElektronikKelepceTakip.Forms.Editors
{
    // Tüm düzenleme pencerelerinin ortak atası.
    // Alanlar DevExpress LayoutControl ile başlıklı gruplar halinde, iki sütunlu ve hizalı yerleşir.
    // Kaydet, İptal ve hata gösterimi burada; alt sınıflar sadece alanlarını ve kaydetme kuralını yazar.
    public abstract class EditFormBase : XtraForm
    {
        private const int FormWidth = 580;

        private readonly LayoutControl _layout = new() { Dock = DockStyle.Fill };
        private readonly DXErrorProvider _errors = new();
        private readonly LabelControl _lblError = new();
        private LayoutControlGroup _currentGroup;
        private BaseLayoutItem? _lastItem;

        // Alt sınıf hatanın hangi alanda olduğunu belirtirse, o alanın yanında kırmızı işaret çıkar
        protected Control? ErrorField { get; set; }

        protected EditFormBase(string title)
        {
            Text = title;
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            IconOptions.ShowIcon = false;

            _layout.Root.GroupBordersVisible = false;
            _layout.Root.Padding = new DevExpress.XtraLayout.Utils.Padding(16, 16, 12, 4);
            _layout.AllowCustomization = false;   // Kullanıcı sağ tıkla alanların yerini değiştiremesin
            _currentGroup = _layout.Root;

            // --- Alt kısım: hata mesajı + butonlar ---
            var bottom = new PanelControl { Dock = DockStyle.Bottom, Height = 64, BorderStyle = BorderStyles.NoBorder };

            _lblError.Appearance.ForeColor = DxTheme.DangerText;
            _lblError.Appearance.Font = new Font("Segoe UI", 9.5f);
            _lblError.AutoSizeMode = LabelAutoSizeMode.Vertical;
            _lblError.Location = new Point(20, 10);
            _lblError.Width = FormWidth - 260;
            bottom.Controls.Add(_lblError);

            var btnSave = DxTheme.Button("Kaydet", IconFactory.Document, primary: true);
            btnSave.Click += (s, e) => Save();
            var btnCancel = DxTheme.Button("İptal");
            btnCancel.Width = 90;
            btnCancel.DialogResult = DialogResult.Cancel;

            btnSave.Location = new Point(FormWidth - btnSave.Width - 20, 14);
            btnCancel.Location = new Point(btnSave.Left - btnCancel.Width - 8, 14);
            bottom.Controls.Add(btnSave);
            bottom.Controls.Add(btnCancel);

            AcceptButton = btnSave;
            CancelButton = btnCancel;

            Controls.Add(_layout);
            Controls.Add(bottom);

            // Pencere yüksekliği alanların toplam yüksekliğine göre ayarlansın
            Load += (s, e) =>
            {
                ClientSize = new Size(FormWidth, _layout.Root.MinSize.Height + bottom.Height + 8);
                CenterToParent();   // Boyut değişti: pencereyi yeniden ortala, ekranın altına taşmasın
            };
        }

        // Alt sınıf: alanlardaki değerleri nesneye aktarır. Bir sorun varsa false döner ve hatayı yazar.
        protected abstract bool TryApply(out string? error);

        // =====================================================================
        // Alan ekleme yardımcıları
        // =====================================================================

        // Başlıklı yeni bir grup başlatır: sonraki alanlar bu grubun içine eklenir
        protected LayoutControlGroup BeginGroup(string caption)
        {
            _currentGroup = _layout.Root.AddGroup(caption);
            _currentGroup.AppearanceGroup.ForeColor = AppColors.Accent;
            _currentGroup.AppearanceGroup.Font = new Font("Segoe UI Semibold", 9.75f);
            _currentGroup.AppearanceGroup.Options.UseForeColor = true;
            _currentGroup.AppearanceGroup.Options.UseFont = true;
            _lastItem = null;
            return _currentGroup;
        }

        // Bir etiket + giriş kutusu ekler. sameRow: true ise bir önceki alanın sağına (iki sütun).
        // Generic metot: hangi kontrol verilirse aynı türde geri döner.
        protected TControl AddField<TControl>(string label, TControl control, bool sameRow = false) where TControl : Control
        {
            if (control is BaseEdit editor)
            {
                editor.Properties.Appearance.Font = new Font("Segoe UI", 10f);
                editor.Properties.Appearance.Options.UseFont = true;
            }

            var item = new LayoutControlItem { Control = control, Text = label, TextLocation = Locations.Top };
            item.AppearanceItemCaption.ForeColor = AppColors.SecondaryText;
            item.AppearanceItemCaption.Options.UseForeColor = true;

            if (sameRow && _lastItem != null)
                _currentGroup.AddItem(item, _lastItem, InsertType.Right);
            else
                _currentGroup.AddItem(item);

            _lastItem = item;
            return control;
        }

        // Liste gibi uzun kontroller için alanın yüksekliğini sabitler
        protected void SetFieldHeight(Control control, int height)
        {
            if (_layout.GetItemByControl(control) is LayoutControlItem item)
            {
                item.SizeConstraintsType = SizeConstraintsType.Custom;
                item.MinSize = new Size(100, height);
                item.MaxSize = new Size(0, height);   // 0: genişlik serbest
            }
        }

        protected static TextEdit TextField(string value, int maxLength = 100, bool digitsOnly = false)
        {
            var edit = new TextEdit { Text = value };
            edit.Properties.MaxLength = maxLength;
            if (digitsOnly)
            {
                // Sadece rakam, boşluk ve silme tuşu
                edit.KeyPress += (s, e) =>
                {
                    if (!char.IsDigit(e.KeyChar) && !char.IsControl(e.KeyChar) && e.KeyChar != ' ')
                        e.Handled = true;
                };
            }
            return edit;
        }

        protected static SpinEdit Number(decimal min, decimal max, decimal value, decimal increment = 1)
        {
            var spin = new SpinEdit();
            spin.Properties.MinValue = min;
            spin.Properties.MaxValue = max;
            spin.Properties.Increment = increment;
            spin.Properties.IsFloatValue = false;
            spin.Value = Math.Clamp(value, min, max);
            return spin;
        }

        // Sadece listeden seçilebilen açılır liste
        protected static ComboBoxEdit Choice(IEnumerable<string> items, int selectedIndex)
        {
            var combo = new ComboBoxEdit();
            combo.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            combo.Properties.Items.AddRange(items.ToArray());
            combo.SelectedIndex = selectedIndex;
            return combo;
        }

        protected static DateEdit Date(DateTime value)
        {
            var date = new DateEdit { DateTime = value };
            date.Properties.DisplayFormat.FormatType = FormatType.DateTime;
            date.Properties.DisplayFormat.FormatString = "dd.MM.yyyy";
            date.Properties.EditFormat.FormatType = FormatType.DateTime;
            date.Properties.EditFormat.FormatString = "dd.MM.yyyy";
            return date;
        }

        // "TC kimlik numarası ... (Parameter 'TcNo')" → sadece Türkçe kısmı
        protected static string CleanMessage(ArgumentException ex) => ex.Message.Split(" (Parameter")[0];

        private void Save()
        {
            _errors.ClearErrors();
            ErrorField = null;

            if (TryApply(out string? error))
            {
                DialogResult = DialogResult.OK;
                return;
            }

            error ??= "Lütfen alanları kontrol edin.";
            _lblError.Text = error;

            // Hatalı alanın yanında kırmızı işaret ve alana odaklan
            if (ErrorField is BaseEdit field)
            {
                _errors.SetError(field, error, ErrorType.Critical);
                field.Focus();
            }
        }
    }
}
