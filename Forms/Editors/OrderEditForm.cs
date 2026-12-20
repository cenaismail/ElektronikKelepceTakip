using ElektronikKelepceTakip.Core.Entities;

namespace ElektronikKelepceTakip.Forms.Editors
{
    public class OrderEditForm : EditFormBase
    {
        private readonly ProtectionOrder _order;
        private readonly List<MonitoredPerson> _people;
        private readonly List<Victim> _victims;

        private readonly ComboBox _cmbPerson;
        private readonly ComboBox _cmbVictim;
        private readonly NumericUpDown _numDistance;
        private readonly DateTimePicker _dtStart;
        private readonly DateTimePicker _dtEnd;

        public ProtectionOrder Result => _order;

        public OrderEditForm(ProtectionOrder? existing, List<MonitoredPerson> people, List<Victim> victims)
            : base(existing == null ? "Yeni tedbir kararı" : "Tedbir kararını düzenle")
        {
            _order = existing ?? new ProtectionOrder();
            _people = people;
            _victims = victims;

            _cmbPerson = AddField("Yükümlü", new ComboBox());
            _cmbPerson.Items.AddRange(people.Select(p => (object)p.FullName).ToArray());
            _cmbPerson.SelectedIndex = people.FindIndex(p => p.Id == _order.MonitoredPersonId);

            _cmbVictim = AddField("Korunan mağdur", new ComboBox());
            _cmbVictim.Items.AddRange(victims.Select(v => (object)v.FullName).ToArray());
            _cmbVictim.SelectedIndex = victims.FindIndex(v => v.Id == _order.VictimId);

            _numDistance = AddField("Yaklaşma mesafesi (m)", Number(50, 2000, _order.MinDistanceMeters, 10));

            _dtStart = AddField("Başlangıç tarihi", new DateTimePicker { Format = DateTimePickerFormat.Short, Value = _order.StartDate });
            _dtEnd = AddField("Bitiş tarihi", new DateTimePicker { Format = DateTimePickerFormat.Short, Value = _order.EndDate });
        }

        protected override bool TryApply(out string? error)
        {
            error = null;

            if (_cmbPerson.SelectedIndex < 0 || _cmbVictim.SelectedIndex < 0)
            {
                error = "Yükümlüyü ve korunan mağduru seçin.";
                return false;
            }

            if (_dtEnd.Value.Date <= _dtStart.Value.Date)
            {
                error = "Bitiş tarihi başlangıç tarihinden sonra olmalıdır.";
                return false;
            }

            try
            {
                _order.MinDistanceMeters = (int)_numDistance.Value;
            }
            catch (ArgumentException ex)
            {
                error = CleanMessage(ex);
                return false;
            }

            _order.MonitoredPersonId = _people[_cmbPerson.SelectedIndex].Id;
            _order.VictimId = _victims[_cmbVictim.SelectedIndex].Id;
            _order.MonitoredPerson = null!;   // Sadece Id'ler kaydedilsin
            _order.Victim = null!;
            _order.StartDate = _dtStart.Value.Date;
            _order.EndDate = _dtEnd.Value.Date;
            return true;
        }
    }
}
