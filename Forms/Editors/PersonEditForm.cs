using ElektronikKelepceTakip.Core.Entities;
using ElektronikKelepceTakip.Core.Enums;
using ElektronikKelepceTakip.Helpers;

namespace ElektronikKelepceTakip.Forms.Editors
{
    public class PersonEditForm : EditFormBase
    {
        private readonly MonitoredPerson _person;
        private readonly List<CrimeType> _crimeTypes;

        private readonly TextBox _txtFirstName;
        private readonly TextBox _txtLastName;
        private readonly TextBox _txtTcNo;
        private readonly TextBox _txtPhone;
        private readonly ComboBox _cmbCrimeType;
        private readonly ComboBox _cmbLegalBasis;
        private readonly ComboBox _cmbStatus;
        private readonly NumericUpDown _numBattery;
        private readonly NumericUpDown _numX;
        private readonly NumericUpDown _numY;

        public MonitoredPerson Result => _person;

        public PersonEditForm(MonitoredPerson? existing, List<CrimeType> crimeTypes)
            : base(existing == null ? "Yeni izlenen kişi" : "İzlenen kişiyi düzenle")
        {
            // Yeni kişi haritanın ortasında, pili dolu başlar
            _person = existing ?? new MonitoredPerson { X = 1000, Y = 600, BatteryLevel = 100 };
            _crimeTypes = crimeTypes;

            _txtFirstName = AddField("Ad", new TextBox { Text = _person.FirstName });
            _txtLastName = AddField("Soyad", new TextBox { Text = _person.LastName });
            _txtTcNo = AddField("TC kimlik no", new TextBox { Text = _person.TcNo, MaxLength = 11 });
            _txtPhone = AddField("Telefon", new TextBox { Text = _person.Phone, PlaceholderText = "0500 000 00 00" });

            _cmbCrimeType = AddField("Suç türü", new ComboBox());
            _cmbCrimeType.Items.AddRange(crimeTypes.Select(c => (object)c.Name).ToArray());
            _cmbCrimeType.SelectedIndex = crimeTypes.FindIndex(c => c.Id == _person.CrimeTypeId);

            _cmbLegalBasis = AddField("Yasal dayanak", new ComboBox());
            _cmbLegalBasis.Items.AddRange(Enum.GetValues<LegalBasis>().Select(b => (object)DisplayText.Of(b)).ToArray());
            _cmbLegalBasis.SelectedIndex = (int)_person.LegalBasis;

            _cmbStatus = AddField("Durum", new ComboBox());
            _cmbStatus.Items.AddRange(Enum.GetValues<MonitoringStatus>().Select(s => (object)DisplayText.Of(s)).ToArray());
            _cmbStatus.SelectedIndex = (int)_person.Status;

            _numBattery = AddField("Pil (%)", Number(0, 100, _person.BatteryLevel));
            _numX = AddField("Konum X (m)", Number(0, 2000, (decimal)_person.X, 10));
            _numY = AddField("Konum Y (m)", Number(0, 1200, (decimal)_person.Y, 10));
        }

        protected override bool TryApply(out string? error)
        {
            error = null;

            if (string.IsNullOrWhiteSpace(_txtFirstName.Text) || string.IsNullOrWhiteSpace(_txtLastName.Text))
            {
                error = "Ad ve soyad boş bırakılamaz.";
                return false;
            }

            if (_cmbCrimeType.SelectedIndex < 0)
            {
                error = "Bir suç türü seçin.";
                return false;
            }

            try
            {
                // Kapsülleme: değer geçersizse sınıfın kendisi hata fırlatır, burada yakalayıp gösteriyoruz
                _person.TcNo = _txtTcNo.Text.Trim();
                _person.BatteryLevel = (int)_numBattery.Value;
            }
            catch (ArgumentException ex)
            {
                error = CleanMessage(ex);
                return false;
            }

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
