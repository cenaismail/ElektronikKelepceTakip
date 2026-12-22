using ElektronikKelepceTakip.Core.Entities;
using ElektronikKelepceTakip.Data.Repositories;
using ElektronikKelepceTakip.Forms.Editors;

namespace ElektronikKelepceTakip.Forms.Pages
{
    public class ZonesPage : CrudPageBase<RestrictedZone>
    {
        private readonly RestrictedZoneRepository _zoneRepository;
        private List<int> _lastCrimeTypeIds = new();

        public ZonesPage(Action? onDataChanged) : this(new RestrictedZoneRepository(), onDataChanged) { }

        private ZonesPage(RestrictedZoneRepository repository, Action? onDataChanged) : base(repository, onDataChanged)
        {
            _zoneRepository = repository;
        }

        public override string Title => "Yasaklı bölgeler";

        protected override string NewButtonText => "Yeni bölge";

        protected override IEnumerable<GridColumnDef> DefineColumns() => new GridColumnDef[]
        {
            new("Bölge adı", z => z.Name, 220),
            new("Şekil", z => z is CircleZone ? "Daire" : "Dikdörtgen", 110),
            new("Boyut", z => z switch
            {
                CircleZone c => $"Yarıçap {c.Radius:0} m",
                RectangleZone r => $"{r.Width:0} × {r.Height:0} m",
                _ => "-"
            }, 160),
            new("Yasak olduğu suç türleri", z => string.Join(", ", z.ZoneCrimeRules.Select(r => r.CrimeType?.Name)), 300)
        };

        protected override string Summary(IReadOnlyList<RestrictedZone> zones) =>
            $"{zones.Count} bölge  ·  {zones.Count(z => z is CircleZone)} daire  ·  {zones.Count(z => z is RectangleZone)} dikdörtgen";

        protected override string Describe(RestrictedZone z) => z.Name;

        protected override RestrictedZone? ShowEditor(RestrictedZone? existing)
        {
            var crimeTypes = new Repository<CrimeType>().GetAll();
            using var form = new ZoneEditForm(existing, crimeTypes);
            if (form.ShowDialog(FindForm()) != DialogResult.OK)
                return null;

            _lastCrimeTypeIds = form.SelectedCrimeTypeIds.ToList();
            return form.Result;
        }

        // Bölge kaydedildikten sonra suç türü kurallarını yaz (çoka çok ilişki)
        protected override void AfterSave(RestrictedZone zone) =>
            _zoneRepository.SetCrimeTypes(zone.Id, _lastCrimeTypeIds);

        protected override string DeleteConflictMessage =>
            "Bu bölgeyle ilgili alarm kayıtları olduğu için silinemiyor.";
    }
}
