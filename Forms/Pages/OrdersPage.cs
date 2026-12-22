using DevExpress.XtraEditors;
using ElektronikKelepceTakip.Core.Entities;
using ElektronikKelepceTakip.Data.Repositories;
using ElektronikKelepceTakip.Forms.Editors;
using ElektronikKelepceTakip.Helpers;

namespace ElektronikKelepceTakip.Forms.Pages
{
    public class OrdersPage : CrudPageBase<ProtectionOrder>
    {
        private const int EndColumn = 4;
        private const int StatusColumn = 5;
        private const int ExpiringDays = 7;   // Bitişine bu kadar gün kalan karar uyarı rengiyle gösterilir

        public OrdersPage(Action? onDataChanged) : base(new ProtectionOrderRepository(), onDataChanged) { }

        public override string Title => "Tedbir kararları";
        protected override string NewButtonText => "Yeni karar";

        protected override IEnumerable<GridColumnDef> DefineColumns() => new GridColumnDef[]
        {
            new("Yükümlü", o => o.MonitoredPerson?.FullName ?? "-", 190),
            new("Korunan mağdur", o => o.Victim?.FullName ?? "-", 190),
            new("Yaklaşma mesafesi", o => o.MinDistanceMeters, 150, typeof(int), "0 m"),
            new("Başlangıç", o => o.StartDate, 110, typeof(DateTime), "dd.MM.yyyy"),
            new("Bitiş", o => o.EndDate, 110, typeof(DateTime), "dd.MM.yyyy"),
            new("Durum", StatusText, 150)
        };

        private static string StatusText(ProtectionOrder o) =>
            !o.IsActive ? (DateTime.Today < o.StartDate ? "Henüz başlamadı" : "Süresi doldu")
            : IsExpiring(o) ? $"Geçerli · {(o.EndDate - DateTime.Today).Days} gün kaldı"
            : "Geçerli";

        private static bool IsExpiring(ProtectionOrder o) =>
            o.IsActive && (o.EndDate - DateTime.Today).TotalDays <= ExpiringDays;

        // Süresi dolan kırmızı, dolmak üzere olan turuncu: görevli yenilenmesi gereken kararı fark etsin
        protected override Color? CellColor(ProtectionOrder o, int columnIndex)
        {
            if (columnIndex != StatusColumn && columnIndex != EndColumn)
                return null;
            if (!o.IsActive)
                return AppColors.Critical;
            return IsExpiring(o) ? AppColors.Warning : columnIndex == StatusColumn ? AppColors.Success : null;
        }

        protected override string Summary(IReadOnlyList<ProtectionOrder> orders)
        {
            int active = orders.Count(o => o.IsActive);
            int expiring = orders.Count(IsExpiring);
            return $"{orders.Count} karar  ·  {active} geçerli  ·  {expiring} karar {ExpiringDays} gün içinde bitiyor";
        }

        protected override string Describe(ProtectionOrder o) =>
            $"{o.MonitoredPerson?.FullName} → {o.Victim?.FullName} tedbir kararı";

        protected override ProtectionOrder? ShowEditor(ProtectionOrder? existing)
        {
            var people = new MonitoredPersonRepository().GetAll();
            var victims = new Repository<Victim>().GetAll();

            if (people.Count == 0 || victims.Count == 0)
            {
                XtraMessageBox.Show("Tedbir kararı eklemek için önce en az bir izlenen kişi ve bir mağdur kaydedin.",
                    "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return null;
            }

            using var form = new OrderEditForm(existing, people, victims);
            return form.ShowDialog(FindForm()) == DialogResult.OK ? form.Result : null;
        }
    }
}
