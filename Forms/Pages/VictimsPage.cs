using ElektronikKelepceTakip.Core.Entities;
using ElektronikKelepceTakip.Data.Repositories;
using ElektronikKelepceTakip.Forms.Editors;

namespace ElektronikKelepceTakip.Forms.Pages
{
    public class VictimsPage : CrudPageBase<Victim>
    {
        public VictimsPage(Action? onDataChanged) : base(new Repository<Victim>(), onDataChanged) { }

        public override string Title => "Mağdurlar";

        protected override void DefineColumns(DataGridView grid)
        {
            AddColumn(grid, "Ad soyad", 220);
            AddColumn(grid, "Telefon", 160);
            AddColumn(grid, "Son konum", 200);
        }

        protected override object[] ToRow(Victim v) => new object[]
        {
            v.FullName, v.Phone, $"X {v.X:0} m · Y {v.Y:0} m"
        };

        protected override bool Matches(Victim v, string search) =>
            Has(v.FullName, search) || Has(v.Phone, search);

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
