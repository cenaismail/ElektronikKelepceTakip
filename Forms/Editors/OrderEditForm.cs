using DevExpress.XtraEditors;
using ElektronikKelepceTakip.Core.Entities;

namespace ElektronikKelepceTakip.Forms.Editors
{
    public class OrderEditForm : EditFormBase
    {
        private readonly ProtectionOrder _order;
        private readonly List<MonitoredPerson> _people;
        private readonly List<Victim> _victims;

        private readonly ComboBoxEdit _cmbPerson;
        private readonly ComboBoxEdit _cmbVictim;
        private readonly SpinEdit _numDistance;
        private readonly DateEdit _dtStart;
        private readonly DateEdit _dtEnd;

        public ProtectionOrder Result => _order;

        public OrderEditForm(ProtectionOrder? existing, List<MonitoredPerson> people, List<Victim> victims)
            : base(existing == null ? "Yeni tedbir kararı" : "Tedbir kararını düzenle")
        {
            _order = existing ?? new ProtectionOrder();
            _people = people;
            _victims = victims;

            BeginGroup("Taraflar");
            _cmbPerson = AddField("Yükümlü", Choice(people.Select(p => p.FullName), people.FindIndex(p => p.Id == _order.MonitoredPersonId)));
            _cmbVictim = AddField("Korunan mağdur", Choice(victims.Select(v => v.FullName), victims.FindIndex(v => v.Id == _order.VictimId)), sameRow: true);

            BeginGroup("Karar bilgileri");
            _numDistance = AddField("Yaklaşmama mesafesi (m)", Number(50, 2000, _order.MinDistanceMeters, 10));
            _dtStart = AddField("Başlangıç tarihi", Date(_order.StartDate));
            _dtEnd = AddField("Bitiş tarihi", Date(_order.EndDate), sameRow: true);
        }

        protected override bool TryApply(out string? error)
        {
            error = null;

            if (_cmbPerson.SelectedIndex < 0 || _cmbVictim.SelectedIndex < 0)
            {
                ErrorField = _cmbPerson.SelectedIndex < 0 ? _cmbPerson : _cmbVictim;
                error = "Yükümlüyü ve korunan mağduru seçin.";
                return false;
            }

            if (_dtEnd.DateTime.Date <= _dtStart.DateTime.Date)
            {
                ErrorField = _dtEnd;
                error = "Bitiş tarihi başlangıç tarihinden sonra olmalıdır.";
                return false;
            }

            try
            {
                _order.MinDistanceMeters = (int)_numDistance.Value;
            }
            catch (ArgumentException ex)
            {
                ErrorField = _numDistance;
                error = CleanMessage(ex);
                return false;
            }

            _order.MonitoredPersonId = _people[_cmbPerson.SelectedIndex].Id;
            _order.VictimId = _victims[_cmbVictim.SelectedIndex].Id;
            _order.MonitoredPerson = null!;   // Sadece Id'ler kaydedilsin
            _order.Victim = null!;
            _order.StartDate = _dtStart.DateTime.Date;
            _order.EndDate = _dtEnd.DateTime.Date;
            return true;
        }
    }
}
