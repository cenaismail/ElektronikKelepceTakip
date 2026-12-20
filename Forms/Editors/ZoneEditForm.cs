using ElektronikKelepceTakip.Core.Entities;

namespace ElektronikKelepceTakip.Forms.Editors
{
    public class ZoneEditForm : EditFormBase
    {
        private readonly RestrictedZone? _existing;
        private readonly List<CrimeType> _crimeTypes;

        private readonly TextBox _txtName;
        private readonly ComboBox _cmbShape;
        private readonly NumericUpDown _numCenterX;
        private readonly NumericUpDown _numCenterY;
        private readonly NumericUpDown _numRadius;
        private readonly NumericUpDown _numLeft;
        private readonly NumericUpDown _numTop;
        private readonly NumericUpDown _numWidth;
        private readonly NumericUpDown _numHeight;
        private readonly CheckedListBox _lstCrimeTypes;

        public RestrictedZone Result { get; private set; } = null!;
        public List<int> SelectedCrimeTypeIds { get; } = new();

        public ZoneEditForm(RestrictedZone? existing, List<CrimeType> crimeTypes)
            : base(existing == null ? "Yeni yasaklı bölge" : "Yasaklı bölgeyi düzenle")
        {
            _existing = existing;
            _crimeTypes = crimeTypes;

            var circle = existing as CircleZone;
            var rect = existing as RectangleZone;

            _txtName = AddField("Bölge adı", new TextBox { Text = existing?.Name ?? "" });

            _cmbShape = AddField("Şekil", new ComboBox());
            _cmbShape.Items.AddRange(new object[] { "Daire", "Dikdörtgen" });
            _cmbShape.SelectedIndex = rect != null ? 1 : 0;
            _cmbShape.Enabled = existing == null;   // Var olan bölgenin şekli değiştirilemez
            _cmbShape.SelectedIndexChanged += (s, e) => UpdateShapeFields();

            _numCenterX = AddField("Merkez X (m)", Number(0, 2000, (decimal)(circle?.CenterX ?? 1000), 10));
            _numCenterY = AddField("Merkez Y (m)", Number(0, 1200, (decimal)(circle?.CenterY ?? 600), 10));
            _numRadius = AddField("Yarıçap (m)", Number(20, 600, (decimal)(circle?.Radius ?? 100), 10));

            _numLeft = AddField("Sol kenar X (m)", Number(0, 2000, (decimal)(rect?.Left ?? 900), 10));
            _numTop = AddField("Üst kenar Y (m)", Number(0, 1200, (decimal)(rect?.Top ?? 500), 10));
            _numWidth = AddField("Genişlik (m)", Number(20, 2000, (decimal)(rect?.Width ?? 200), 10));
            _numHeight = AddField("Yükseklik (m)", Number(20, 1200, (decimal)(rect?.Height ?? 150), 10));

            _lstCrimeTypes = AddField("Yasak olduğu suç türleri", new CheckedListBox { Height = 110, CheckOnClick = true });
            var selectedIds = existing?.ZoneCrimeRules.Select(r => r.CrimeTypeId).ToHashSet() ?? new HashSet<int>();
            foreach (var crimeType in crimeTypes)
                _lstCrimeTypes.Items.Add(crimeType.Name, selectedIds.Contains(crimeType.Id));

            UpdateShapeFields();
        }

        // Seçilen şekle göre ilgili alanlar aktif olsun
        private void UpdateShapeFields()
        {
            bool isCircle = _cmbShape.SelectedIndex == 0;
            foreach (var field in new[] { _numCenterX, _numCenterY, _numRadius })
                field.Enabled = isCircle;
            foreach (var field in new[] { _numLeft, _numTop, _numWidth, _numHeight })
                field.Enabled = !isCircle;
        }

        protected override bool TryApply(out string? error)
        {
            error = null;

            if (string.IsNullOrWhiteSpace(_txtName.Text))
            {
                error = "Bölge adı boş bırakılamaz.";
                return false;
            }

            if (_lstCrimeTypes.CheckedIndices.Count == 0)
            {
                error = "Bölgenin yasak olduğu en az bir suç türü seçin.";
                return false;
            }

            // Kalıtım: hangi şekil seçildiyse o alt sınıftan nesne
            RestrictedZone zone = _existing ?? (_cmbShape.SelectedIndex == 0 ? new CircleZone() : (RestrictedZone)new RectangleZone());

            switch (zone)
            {
                case CircleZone circle:
                    circle.CenterX = (float)_numCenterX.Value;
                    circle.CenterY = (float)_numCenterY.Value;
                    circle.Radius = (float)_numRadius.Value;
                    break;
                case RectangleZone rect:
                    rect.Left = (float)_numLeft.Value;
                    rect.Top = (float)_numTop.Value;
                    rect.Width = (float)_numWidth.Value;
                    rect.Height = (float)_numHeight.Value;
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
