using ElektronikKelepceTakip.Core.Entities;
using ElektronikKelepceTakip.Data.Repositories;
using ElektronikKelepceTakip.Forms.Editors;

namespace ElektronikKelepceTakip.Forms.Pages
{
    public class VictimsPage : CrudPageBase<Victim>
    {
        public VictimsPage(Action? onDataChanged) : base(new Repository<Victim>(), onDataChanged) { }

        public override string Title => "Mağdurlar";
        protected override string NewButtonText => "Yeni mağdur";

        protected override IEnumerable<GridColumnDef> DefineColumns() => new GridColumnDef[]
        {
            new("Ad soyad", v => v.FullName, 220),
            new("Telefon", v => v.Phone, 160),
            new("Son konum", v => $"X {v.X:0} m · Y {v.Y:0} m", 200),
            new("Son sinyal", v => v.LastSignalTime, 160, typeof(DateTime), "dd.MM.yyyy HH:mm")
        };

        protected override string Summary(IReadOnlyList<Victim> victims) => $"{victims.Count} mağdur";

        protected override string Describe(Victim v) => v.FullName;

        protected override Victim? ShowEditor(Victim? existing)
        {
            using var form = new VictimEditForm(existing);
            return form.ShowDialog(FindForm()) == DialogResult.OK ? form.Result : null;
        }

        protected override string DeleteConflictMessage =>
            "Bu mağdura ait alarm kayıtları olduğu için silinemiyor.";
    }
}
