using System.IO;
using QuestPDF.Drawing;

namespace ElektronikKelepceTakip.Reports
{
    // QuestPDF 2026.9'dan itibaren Windows'un yazı tiplerini kendiliğinden kullanmıyor.
    // Raporlarda kullanacağımız Segoe UI dosyalarını programın açılışında bir kez tanıtıyoruz.
    public static class ReportFonts
    {
        // Segoe UI bulunamazsa QuestPDF'in kendi içinde gelen Lato yazı tipi kullanılır (Türkçe karakterleri destekler)
        public static string Family { get; private set; } = "Lato";

        public static void Register()
        {
            string fontsFolder = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
            string[] files = { "segoeui.ttf", "seguisb.ttf", "segoeuib.ttf" };   // normal, yarı kalın, kalın

            bool registered = false;
            foreach (var file in files)
            {
                string path = Path.Combine(fontsFolder, file);
                if (!File.Exists(path))
                    continue;

                using var stream = File.OpenRead(path);
                FontManager.RegisterFont(stream);
                registered = true;
            }

            if (registered)
                Family = "Segoe UI";
        }
    }
}
