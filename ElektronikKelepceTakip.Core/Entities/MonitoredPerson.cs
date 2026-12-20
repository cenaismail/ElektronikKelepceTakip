using ElektronikKelepceTakip.Core.Enums;

namespace ElektronikKelepceTakip.Core.Entities
{
    public class MonitoredPerson : IEntity
    {
        private string _tcNo = string.Empty;
        private int _batteryLevel = 100;

        public int Id { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;

        public string TcNo
        {
            get => _tcNo;
            set
            {
                if (value.Length != 11 || !value.All(char.IsDigit) || value[0] == '0')
                    throw new ArgumentException("TC kimlik numarası 11 haneli olmalı ve 0 ile başlamamalıdır.", nameof(TcNo));

                _tcNo = value;
            }
        }

        public string Phone { get; set; } = string.Empty;
        public string PhotoPath { get; set; } = string.Empty;

        public int BatteryLevel
        {
            get => _batteryLevel;
            set
            {
                if (value < 0 || value > 100)
                    throw new ArgumentOutOfRangeException(nameof(BatteryLevel), "Pil seviyesi 0 ile 100 arasında olmalıdır.");

                _batteryLevel = value;
            }
        }

        // Haritadaki son bilinen konum
        public float X { get; set; }
        public float Y { get; set; }

        public DateTime LastSignalTime { get; set; } = DateTime.Now;
        public bool IsTampered { get; set; }

        public MonitoringStatus Status { get; set; } = MonitoringStatus.Active;
        public LegalBasis LegalBasis { get; set; }

        // Suç türü ilişkisi
        public int CrimeTypeId { get; set; }
        public CrimeType CrimeType { get; set; } = null!;

        // Bu kişi hakkındaki tedbir kararları
        public List<ProtectionOrder> ProtectionOrders { get; set; } = new();

        // Hesaplanan property, veritabanına kaydedilmez
        public string FullName => $"{FirstName} {LastName}";
    }
}