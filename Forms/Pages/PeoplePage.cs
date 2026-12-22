using DevExpress.XtraGrid.Views.Grid;
using ElektronikKelepceTakip.Core.Entities;
using ElektronikKelepceTakip.Core.Enums;
using ElektronikKelepceTakip.Data.Repositories;
using ElektronikKelepceTakip.Forms.Editors;
using ElektronikKelepceTakip.Helpers;

namespace ElektronikKelepceTakip.Forms.Pages
{
    public class PeoplePage : CrudPageBase<MonitoredPerson>
    {
        private const int StatusColumn = 5;
        private const int BatteryColumn = 6;
        private const int LowBattery = 20;

        public PeoplePage(Action? onDataChanged) : base(new MonitoredPersonRepository(), onDataChanged) { }

        public override string Title => "İzlenen kişiler";
        protected override string NewButtonText => "Yeni kişi";

        protected override IEnumerable<GridColumnDef> DefineColumns() => new GridColumnDef[]
        {
            new("Ad soyad", p => p.FullName, 170),
            new("TC kimlik no", p => p.TcNo, 120),
            new("Telefon", p => p.Phone, 130),
            new("Suç türü", p => p.CrimeType?.Name ?? "-", 150),
            new("Hukuki dayanak", p => DisplayText.Of(p.LegalBasis), 210),
            new("Durum", p => DisplayText.Of(p.Status), 120),
            new("Pil", p => p.BatteryLevel, 130, typeof(int))
        };

        // Pil sütunu: solda yüzde, sağda ince bir çubuk. %20'nin altı kırmızı.
        // Hücreyi kendimiz çiziyoruz (CustomDrawCell): hazır ilerleme çubuğu tabloda çok baskın duruyordu.
        protected override void CustomizeColumns(GridView view)
        {
            var column = ColumnAt(BatteryColumn);
            view.CustomDrawCell += (s, e) =>
            {
                if (e.Column != column || e.CellValue is not int level)
                    return;

                e.DisplayText = string.Empty;   // Tablonun kendi "90" yazısı çizilmesin
                e.DefaultDraw();                // Sadece satırın arka planı (seçili satır rengi vb.)
                var bounds = e.Bounds;
                Color color = level < LowBattery ? AppColors.Critical : level < 30 ? AppColors.Warning : AppColors.Success;

                // Yüzde yazısı
                var textArea = new Rectangle(bounds.X + 4, bounds.Y, 44, bounds.Height);
                TextRenderer.DrawText(e.Cache.Graphics, $"%{level}", e.Appearance.Font, textArea,
                    level < LowBattery ? AppColors.Critical : AppColors.PrimaryText,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left);

                // İnce çubuk: gri zemin + renkli dolu kısım
                int barX = textArea.Right + 4;
                int barWidth = Math.Max(20, bounds.Right - barX - 12);
                var track = new Rectangle(barX, bounds.Y + bounds.Height / 2 - 3, barWidth, 6);
                e.Cache.FillRectangle(Color.FromArgb(48, 52, 60), track);
                e.Cache.FillRectangle(color, new Rectangle(track.X, track.Y, track.Width * level / 100, track.Height));

                e.Handled = true;   // Varsayılan "90" yazısı tekrar çizilmesin
            };
        }

        protected override Color? CellColor(MonitoredPerson p, int columnIndex) => columnIndex == StatusColumn
            ? p.Status switch
            {
                MonitoringStatus.Active => AppColors.Success,
                MonitoringStatus.Transferred => AppColors.MutedText,
                _ => AppColors.SecondaryText
            }
            : null;

        protected override string Summary(IReadOnlyList<MonitoredPerson> people)
        {
            int active = people.Count(p => p.Status == MonitoringStatus.Active);
            int lowBattery = people.Count(p => p.BatteryLevel < LowBattery);
            return $"{people.Count} kişi  ·  {active} aktif  ·  {lowBattery} düşük pil";
        }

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
