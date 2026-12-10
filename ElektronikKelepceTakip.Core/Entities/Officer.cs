namespace ElektronikKelepceTakip.Core.Entities
{
    public class Officer
    {
        public int Id { get; set; }
        public string BadgeNumber { get; set; } = string.Empty;   // Sicil no
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Rank { get; set; } = string.Empty;          // Rütbe

        // Şifrenin kendisi değil, geri çevrilemez özeti
        public string PasswordHash { get; set; } = string.Empty;

        public int FailedLoginCount { get; set; }
        public DateTime? LockoutEnd { get; set; }

        public bool IsLockedOut => LockoutEnd.HasValue && LockoutEnd > DateTime.Now;

        public string FullName => $"{Rank} {FirstName} {LastName}";
    }
}