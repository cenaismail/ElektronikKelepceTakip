namespace ElektronikKelepceTakip.Core.Entities
{
    public class ProtectionOrder : IEntity
    {
        private int _minDistanceMeters = 100;

        public int Id { get; set; }

        // Kime karşı: kelepçeli kişi
        public int MonitoredPersonId { get; set; }
        public MonitoredPerson MonitoredPerson { get; set; } = null!;

        // Kimi koruyor: mağdur
        public int VictimId { get; set; }
        public Victim Victim { get; set; } = null!;

        // Mahkemenin belirlediği yaklaşma mesafesi (metre)
        public int MinDistanceMeters
        {
            get => _minDistanceMeters;
            set
            {
                if (value <= 0)
                    throw new ArgumentOutOfRangeException(nameof(MinDistanceMeters), "Yaklaşma mesafesi 0'dan büyük olmalıdır.");

                _minDistanceMeters = value;
            }
        }

        public DateTime StartDate { get; set; } = DateTime.Today;
        public DateTime EndDate { get; set; } = DateTime.Today.AddMonths(6);

        // Karar bugün geçerli mi?
        public bool IsActive => DateTime.Today >= StartDate && DateTime.Today <= EndDate;
    }
}