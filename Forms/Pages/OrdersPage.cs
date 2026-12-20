using ElektronikKelepceTakip.Core.Entities;
using ElektronikKelepceTakip.Data.Repositories;
using ElektronikKelepceTakip.Forms.Editors;

namespace ElektronikKelepceTakip.Forms.Pages
{
    public class OrdersPage : CrudPageBase<ProtectionOrder>
    {
        public OrdersPage(Action? onDataChanged) : base(new ProtectionOrderRepository(), onDataChanged) { }

        public override string Title => "Tedbir kararları";

        protected override void DefineColumns(DataGridView grid)
        {
            AddColumn(grid, "Yükümlü", 190);
            AddColumn(grid, "Korunan mağdur", 190);
            AddColumn(grid, "Yaklaşma mesafesi", 150);
            AddColumn(grid, "Başlangıç", 110);
            AddColumn(grid, "Bitiş", 110);
            AddColumn(grid, "Durum", 140);
        }

        protected override object[] ToRow(ProtectionOrder o) => new object[]
        {
            o.MonitoredPerson?.FullName ?? "-",
            o.Victim?.FullName ?? "-",
            $"{o.MinDistanceMeters} m",
            o.StartDate.ToString("dd.MM.yyyy"),
            o.EndDate.ToString("dd.MM.yyyy"),
            o.IsActive ? "Geçerli" : DateTime.Today < o.StartDate ? "Henüz başlamadı" : "Süresi doldu"
        };

        protected override bool Matches(ProtectionOrder o, string search) =>
            Has(o.MonitoredPerson?.FullName, search) || Has(o.Victim?.FullName, search);

        protected override string Describe(ProtectionOrder o) =>
            $"{o.MonitoredPerson?.FullName} → {o.Victim?.FullName} tedbir kararı";

        protected override ProtectionOrder? ShowEditor(ProtectionOrder? existing)
        {
            var people = new MonitoredPersonRepository().GetAll();
            var victims = new Repository<Victim>().GetAll();

            if (people.Count == 0 || victims.Count == 0)
            {
                MessageBox.Show("Tedbir kararı eklemek için önce en az bir izlenen kişi ve bir mağdur kaydedin.",
                    "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return null;
            }

            using var form = new OrderEditForm(existing, people, victims);
            return form.ShowDialog(FindForm()) == DialogResult.OK ? form.Result : null;
        }
    }
}
