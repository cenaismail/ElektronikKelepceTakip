using DevExpress.XtraEditors;
using DevExpress.XtraLayout;
using ElektronikKelepceTakip.Core.Entities;

namespace ElektronikKelepceTakip.Forms.Editors
{
    public class ZoneEditForm : EditFormBase
    {
        private readonly RestrictedZone? _existing;
        private readonly List<CrimeType> _crimeTypes;

        private readonly TextEdit _txtName;
        private readonly ComboBoxEdit _cmbShape;
        private readonly LayoutControlGroup _circleGroup;
        private readonly LayoutControlGroup _rectGroup;
        private readonly SpinEdit _numCenterX;
        private readonly SpinEdit _numCenterY;
        private readonly SpinEdit _numRadius;
        private readonly SpinEdit _numLeft;
        private readonly SpinEdit _numTop;
        private readonly SpinEdit _numWidth;
        private readonly SpinEdit _numHeight;
        private readonly CheckedListBoxControl _lstCrimeTypes;

        public RestrictedZone Result { get; private set; } = null!;
        public List<int> SelectedCrimeTypeIds { get; } = new();

        public ZoneEditForm(RestrictedZone? existing, List<CrimeType> crimeTypes)
            : base(existing == null ? "Yeni yasaklı bölge" : "Yasaklı bölgeyi düzenle")
        {
            _existing = existing;
            _crimeTypes = crimeTypes;

            var circle = existing as CircleZone;
            var rect = existing as RectangleZone;

            BeginGroup("Bölge");
            _txtName = AddField("Bölge adı", TextField(existing?.Name ?? "", 100));
            _cmbShape = AddField("Şekil", Choice(new[] { "Daire", "Dikdörtgen" }, rect != null ? 1 : 0), sameRow: true);
            _cmbShape.Enabled = existing == null;   // Var olan bölgenin şekli değiştirilemez
            _cmbShape.SelectedIndexChanged += (s, e) => UpdateShapeFields();

            _circleGroup = BeginGroup("Daire");
            _numCenterX = AddField("Merkez X (m)", Number(0, 2000, (decimal)(circle?.CenterX ?? 1000), 10));
            _numCenterY = AddField("Merkez Y (m)", Number(0, 1200, (decimal)(circle?.CenterY ?? 600), 10), sameRow: true);
            _numRadius = AddField("Yarıçap (m)", Number(20, 600, (decimal)(circle?.Radius ?? 100), 10), sameRow: true);

            _rectGroup = BeginGroup("Dikdörtgen");
            _numLeft = AddField("Sol kenar X (m)", Number(0, 2000, (decimal)(rect?.Left ?? 900), 10));
            _numTop = AddField("Üst kenar Y (m)", Number(0, 1200, (decimal)(rect?.Top ?? 500), 10), sameRow: true);
            _numWidth = AddField("Genişlik (m)", Number(20, 2000, (decimal)(rect?.Width ?? 200), 10));
            _numHeight = AddField("Yükseklik (m)", Number(20, 1200, (decimal)(rect?.Height ?? 150), 10), sameRow: true);

            BeginGroup("Kural");
            _lstCrimeTypes = AddField("Bu bölgeye yaklaşması yasak olan suç türleri", new CheckedListBoxControl { CheckOnClick = true });
            var selectedIds = existing?.ZoneCrimeRules.Select(r => r.CrimeTypeId).ToHashSet() ?? new HashSet<int>();
            foreach (var crimeType in crimeTypes)
                _lstCrimeTypes.Items.Add(crimeType.Name, selectedIds.Contains(crimeType.Id));
            SetFieldHeight(_lstCrimeTypes, 120);

            UpdateShapeFields();
        }

        // Seçilen şekle göre ilgili grup aktif olsun
        private void UpdateShapeFields()
        {
            bool isCircle = _cmbShape.SelectedIndex == 0;
            _circleGroup.Enabled = isCircle;
            _rectGroup.Enabled = !isCircle;
        }

        protected override bool TryApply(out string? error)
        {
            error = null;

            if (string.IsNullOrWhiteSpace(_txtName.Text))
            {
                ErrorField = _txtName;
                error = "Bölge adı boş bırakılamaz.";
                return false;
            }

            if (_lstCrimeTypes.CheckedIndices.Count == 0)
            {
                ErrorField = _lstCrimeTypes;
                error = "Bölgenin yasak olduğu en az bir suç türü seçin.";
                return false;
            }

            // Kalıtım: hangi şekil seçildiyse o alt sınıftan nesne
            RestrictedZone zone = _existing ?? (_cmbShape.SelectedIndex == 0 ? new CircleZone() : (RestrictedZone)new RectangleZone());

            switch (zone)
            {
                case CircleZone c:
                    c.CenterX = (float)_numCenterX.Value;
                    c.CenterY = (float)_numCenterY.Value;
                    c.Radius = (float)_numRadius.Value;
                    break;
                case RectangleZone r:
                    r.Left = (float)_numLeft.Value;
                    r.Top = (float)_numTop.Value;
                    r.Width = (float)_numWidth.Value;
                    r.Height = (float)_numHeight.Value;
                    break;
            }

            zone.Name = _txtName.Text.Trim();
            zone.ZoneCrimeRules = new();   // Kurallar ayrıca kaydedilecek

            SelectedCrimeTypeIds.Clear();
            foreach (int index in _lstCrimeTypes.CheckedIndices)
                SelectedCrimeTypeIds.Add(_crimeTypes[index].Id);

            Result = zone;
            return true;
        }
    }
}
