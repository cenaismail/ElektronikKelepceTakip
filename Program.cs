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

            // Veritabanı yoksa oluştur, varsa eksik migration'ları uygula
            using (var db = new ElektronikKelepceTakip.Data.AppDbContext())
            {
                db.Database.Migrate();
                ElektronikKelepceTakip.Data.DbSeeder.Seed(db);
            }
            Application.Run(new Form1());
        }
    }
}