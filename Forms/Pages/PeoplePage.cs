using ElektronikKelepceTakip.Core.Entities;
using ElektronikKelepceTakip.Data.Repositories;
using ElektronikKelepceTakip.Forms.Editors;
using ElektronikKelepceTakip.Helpers;

namespace ElektronikKelepceTakip.Forms.Pages
{
    public class PeoplePage : CrudPageBase<MonitoredPerson>
    {
        public PeoplePage(Action? onDataChanged) : base(new MonitoredPersonRepository(), onDataChanged) { }

        public override string Title => "İzlenen kişiler";

        protected override void DefineColumns(DataGridView grid)
        {
            AddColumn(grid, "Ad soyad", 165);
            AddColumn(grid, "TC kimlik no", 120);
            AddColumn(grid, "Telefon", 145);
            AddColumn(grid, "Suç türü", 175);
            AddColumn(grid, "Yasal dayanak", 215);
            AddColumn(grid, "Durum", 110);
            AddColumn(grid, "Pil", 80);
        }

        protected override object[] ToRow(MonitoredPerson p) => new object[]
        {
            p.FullName, p.TcNo, p.Phone, p.CrimeType?.Name ?? "-",
            DisplayText.Of(p.LegalBasis), DisplayText.Of(p.Status), $"%{p.BatteryLevel}"
        };

        protected override bool Matches(MonitoredPerson p, string search) =>
            Has(p.FullName, search) || Has(p.TcNo, search) || Has(p.CrimeType?.Name, search);

        protected override string Describe(MonitoredPerson p) => p.FullName;

        protected override MonitoredPerson? ShowEditor(MonitoredPerson? existing)
        {
            var crimeTypes = new Repository<CrimeType>().GetAll();
            using var form = new PersonEditForm(existing, crimeTypes);
            return form.ShowDialog(FindForm()) == DialogResult.OK ? form.Result : null;
        }

        protected override string SaveConflictMessage =>
            "Kaydedilemedi: Bu TC kimlik numarasıyla kayıtlı başka bir kişi var.";

        protected override string DeleteConflictMessage =>
            "Bu kişiye ait alarm ve işlem kayıtları olduğu için silinemiyor.\n\n" +
            "Geçmiş kayıtların korunması için kişiyi silmek yerine durumunu \"Takip sona erdi\" olarak değiştirin.";
    }
}
