using ElektronikKelepceTakip.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace ElektronikKelepceTakip.Data
{
    public class AppDbContext : DbContext
    {
        // Her DbSet veritabanında bir tablo demek
        public DbSet<MonitoredPerson> MonitoredPersons => Set<MonitoredPerson>();
        public DbSet<Victim> Victims => Set<Victim>();
        public DbSet<ProtectionOrder> ProtectionOrders => Set<ProtectionOrder>();
        public DbSet<CrimeType> CrimeTypes => Set<CrimeType>();
        public DbSet<RestrictedZone> RestrictedZones => Set<RestrictedZone>();
        public DbSet<ZoneCrimeRule> ZoneCrimeRules => Set<ZoneCrimeRule>();
        public DbSet<Officer> Officers => Set<Officer>();
        public DbSet<Alarm> Alarms => Set<Alarm>();
        public DbSet<LogEntry> LogEntries => Set<LogEntry>();

        protected override void OnConfiguring(DbContextOptionsBuilder options)
        {
            if (!options.IsConfigured)
            {
                // Veritabanı dosyası uygulamanın .exe dosyasının yanında oluşur
                string dbPath = Path.Combine(AppContext.BaseDirectory, "kelepce.db");
                options.UseSqlite($"Data Source={dbPath}");
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Kalıtım: daire ve dikdörtgen bölgeler tek tabloda (TPH),
            // hangisi olduğu ZoneType sütununa yazılır
            modelBuilder.Entity<RestrictedZone>()
                .HasDiscriminator<string>("ZoneType")
                .HasValue<CircleZone>("Circle")
                .HasValue<RectangleZone>("Rectangle");

            // Aynı TC ya da sicil numarasıyla iki kayıt olamaz
            modelBuilder.Entity<MonitoredPerson>()
                .HasIndex(p => p.TcNo).IsUnique();

            modelBuilder.Entity<Officer>()
                .HasIndex(o => o.BadgeNumber).IsUnique();

            // Bir suç türüne bağlı kişi varken o suç türü silinemesin
            modelBuilder.Entity<MonitoredPerson>()
                .HasOne(p => p.CrimeType)
                .WithMany(c => c.MonitoredPersons)
                .HasForeignKey(p => p.CrimeTypeId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}