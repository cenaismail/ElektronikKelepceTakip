using DevExpress.XtraEditors;
using ElektronikKelepceTakip.Helpers;

namespace ElektronikKelepceTakip.Forms.Pages
{
    // Henüz yazılmamış sayfalar için geçici sayfa
    public class PlaceholderPage : PageBase
    {
        private readonly string _title;

        public PlaceholderPage(string title)
        {
            _title = title;

            var label = new LabelControl
            {
                Text = $"{title} sayfası yakında burada olacak.",
                Location = new Point(32, 32)
            };
            label.Appearance.Font = new Font("Segoe UI", 11);
            label.Appearance.ForeColor = AppColors.SecondaryText;
            Controls.Add(label);
        }

        public override string Title => _title;
    }
}