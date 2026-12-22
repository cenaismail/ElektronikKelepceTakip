using DevExpress.XtraEditors;
using ElektronikKelepceTakip.Core.Entities;

namespace ElektronikKelepceTakip.Forms.Editors
{
    public class VictimEditForm : EditFormBase
    {
        private readonly Victim _victim;

        private readonly TextEdit _txtFirstName;
        private readonly TextEdit _txtLastName;
        private readonly TextEdit _txtPhone;
        private readonly SpinEdit _numX;
        private readonly SpinEdit _numY;

        public Victim Result => _victim;

        public VictimEditForm(Victim? existing)
            : base(existing == null ? "Yeni mağdur" : "Mağduru düzenle")
        {
            _victim = existing ?? new Victim { X = 1000, Y = 600 };

            BeginGroup("Kimlik ve iletişim");
            _txtFirstName = AddField("Ad", TextField(_victim.FirstName, 50));
            _txtLastName = AddField("Soyad", TextField(_victim.LastName, 50), sameRow: true);
            _txtPhone = AddField("Telefon (otomatik uyarı SMS'i bu numaraya gider)", TextField(_victim.Phone, 14, digitsOnly: true));
            _txtPhone.Properties.NullValuePrompt = "0500 000 00 00";

            BeginGroup("Konum (simülasyon)");
            _numX = AddField("X (m)", Number(0, 2000, (decimal)_victim.X, 10));
            _numY = AddField("Y (m)", Number(0, 1200, (decimal)_victim.Y, 10), sameRow: true);
        }

        protected override bool TryApply(out string? error)
        {
            error = null;

            if (string.IsNullOrWhiteSpace(_txtFirstName.Text) || string.IsNullOrWhiteSpace(_txtLastName.Text))
            {
                ErrorField = string.IsNullOrWhiteSpace(_txtFirstName.Text) ? _txtFirstName : _txtLastName;
                error = "Ad ve soyad boş bırakılamaz.";
                return false;
            }

            // Mağdura otomatik uyarı SMS'i gideceği için telefon zorunlu
            if (string.IsNullOrWhiteSpace(_txtPhone.Text))
            {
                ErrorField = _txtPhone;
                error = "Mağdura otomatik uyarı gönderilebilmesi için telefon numarası zorunludur.";
                return false;
            }

            _victim.FirstName = _txtFirstName.Text.Trim();
            _victim.LastName = _txtLastName.Text.Trim();
            _victim.Phone = _txtPhone.Text.Trim();
            _victim.X = (float)_numX.Value;
            _victim.Y = (float)_numY.Value;
            return true;
        }
    }
}
