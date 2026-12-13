using DevExpress.XtraEditors;
using ElektronikKelepceTakip.Helpers;

namespace ElektronikKelepceTakip.Forms.Pages
{
    // Ana ekrandaki tüm sayfaların ortak atası
    public class PageBase : XtraUserControl
    {
        public PageBase()
        {
            Appearance.BackColor = AppColors.PageBack;
            Appearance.Options.UseBackColor = true;
        }

        // Üst çubukta görünecek sayfa başlığı. Her sayfa kendi başlığını verir.
        public virtual string Title => "Sayfa";

        // Sayfa her ekrana geldiğinde çağrılır. Örneğin listeyi yenilemek için kullanılır.
        public virtual void OnPageShown() { }
    }
}