using DevExpress.XtraEditors;
using ElektronikKelepceTakip.Core.Entities;
using ElektronikKelepceTakip.Core.Enums;
using ElektronikKelepceTakip.Helpers;

namespace ElektronikKelepceTakip.Forms.Editors
{
    public class PersonEditForm : EditFormBase
    {
        private readonly MonitoredPerson _person;
        private readonly List<CrimeType> _crimeTypes;

        private readonly TextEdit _txtFirstName;
        private readonly TextEdit _txtLastName;
        private readonly TextEdit _txtTcNo;
        private readonly TextEdit _txtPhone;
        private readonly ComboBoxEdit _cmbCrimeType;
        private readonly ComboBoxEdit _cmbLegalBasis;
        private readonly ComboBoxEdit _cmbStatus;
        private readonly SpinEdit _numBattery;
        private readonly SpinEdit _numX;
        private readonly SpinEdit _numY;

        public MonitoredPerson Result => _person;

        public PersonEditForm(MonitoredPerson? existing, List<CrimeType> crimeTypes)
            : base(existing == null ? "Yeni izlenen kişi" : "İzlenen kişiyi düzenle")
        {
            // Yeni kişi haritanın ortasında, pili dolu başlar
            _person = existing ?? new MonitoredPerson { X = 1000, Y = 600, BatteryLevel = 100 };
            _crimeTypes = crimeTypes;

            BeginGroup("Kimlik bilgileri");
            _txtFirstName = AddField("Ad", TextField(_person.FirstName, 50));
            _txtLastName = AddField("Soyad", TextField(_person.LastName, 50), sameRow: true);
            _txtTcNo = AddField("TC kimlik no", TextField(_person.TcNo, 11, digitsOnly: true));
            _txtPhone = AddField("Telefon", TextField(_person.Phone, 14, digitsOnly: true), sameRow: true);
            _txtPhone.Properties.NullValuePrompt = "0500 000 00 00";

            BeginGroup("Takip bilgileri");
            _cmbLegalBasis = AddField("Hukuki dayanak",
                Choice(Enum.GetValues<LegalBasis>().Select(DisplayText.Of), (int)_person.LegalBasis));
            _cmbCrimeType = AddField("Suç türü",
                Choice(crimeTypes.Select(c => c.Name), crimeTypes.FindIndex(c => c.Id == _person.CrimeTypeId)));
            _cmbStatus = AddField("Durum",
                Choice(Enum.GetValues<MonitoringStatus>().Select(DisplayText.Of), (int)_person.Status), sameRow: true);
            _numBattery = AddField("Pil (%)", Number(0, 100, _person.BatteryLevel), sameRow: true);

            BeginGroup("Başlangıç konumu (simülasyon)");
            _numX = AddField("X (m)", Number(0, 2000, (decimal)_person.X, 10));
            _numY = AddField("Y (m)", Number(0, 1200, (decimal)_person.Y, 10), sameRow: true);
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

            if (_cmbCrimeType.SelectedIndex < 0)
            {
                ErrorField = _cmbCrimeType;
                error = "Bir suç türü seçin.";
                return false;
            }

            try
            {
                // Kapsülleme: değer geçersizse sınıfın kendisi hata fırlatır, burada yakalayıp gösteriyoruz
                _person.TcNo = _txtTcNo.Text.Trim();
            }
            catch (ArgumentException ex)
            {
                ErrorField = _txtTcNo;
                error = CleanMessage(ex);
                return false;
            }

            _person.BatteryLevel = (int)_numBattery.Value;
            _person.FirstName = _txtFirstName.Text.Trim();
            _person.LastName = _txtLastName.Text.Trim();
            _person.Phone = _txtPhone.Text.Trim();
            _person.CrimeTypeId = _crimeTypes[_cmbCrimeType.SelectedIndex].Id;
            _person.CrimeType = null!;   // Sadece Id kaydedilsin, suç türü tablosuna dokunulmasın
            _person.LegalBasis = (LegalBasis)_cmbLegalBasis.SelectedIndex;
            _person.Status = (MonitoringStatus)_cmbStatus.SelectedIndex;
            _person.X = (float)_numX.Value;
            _person.Y = (float)_numY.Value;
            return true;
        }
    }
}
