using Microsoft.EntityFrameworkCore;

namespace ElektronikKelepceTakip
{
    internal static class Program
    {
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            // To customize application configuration such as set high DPI settings or default font,
            // see https://aka.ms/applicationconfiguration.
            ApplicationConfiguration.Initialize();

            // PDF raporları için QuestPDF: ücretsiz Community lisansı (bireysel ve eğitim kullanımı)
            QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;
            ElektronikKelepceTakip.Reports.ReportFonts.Register();

            // Veritabanı yoksa oluştur, varsa eksik migration'ları uygula
            using (var db = new ElektronikKelepceTakip.Data.AppDbContext())
            {
                db.Database.Migrate();
                ElektronikKelepceTakip.Data.DbSeeder.Seed(db);
                ElektronikKelepceTakip.Data.DbSeeder.SeedHistory(db);
            }
            // Tüm uygulama için DevExpress teması: WXI, koyu palet
            DevExpress.LookAndFeel.UserLookAndFeel.Default.SetSkinStyle("WXI", "Darkness");
            // Önce giriş ekranı. Giriş başarısızsa ya da pencere kapatılırsa uygulama kapanır.
            ElektronikKelepceTakip.Core.Entities.Officer officer;
            using (var login = new ElektronikKelepceTakip.Forms.LoginForm())
            {
                if (login.ShowDialog() != DialogResult.OK)
                    return;

                officer = login.LoggedInOfficer!;
            }

            Application.Run(new ElektronikKelepceTakip.Forms.MainForm(officer));
        }
    }
}