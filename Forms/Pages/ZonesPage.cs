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

        protected override void DefineColumns(DataGridView grid)
        {
            AddColumn(grid, "Bölge adı", 220);
            AddColumn(grid, "Şekil", 110);
            AddColumn(grid, "Boyut", 160);
            AddColumn(grid, "Yasak olduğu suç türleri", 300);
        }

        protected override object[] ToRow(RestrictedZone z) => new object[]
        {
            z.Name,
            z is CircleZone ? "Daire" : "Dikdörtgen",
            z switch
            {
                CircleZone c => $"Yarıçap {c.Radius:0} m",
                RectangleZone r => $"{r.Width:0} × {r.Height:0} m",
                _ => "-"
            },
            string.Join(", ", z.ZoneCrimeRules.Select(r => r.CrimeType?.Name))
        };

        protected override bool Matches(RestrictedZone z, string search) =>
            Has(z.Name, search) || z.ZoneCrimeRules.Any(r => Has(r.CrimeType?.Name, search));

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
