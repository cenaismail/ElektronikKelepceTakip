namespace ElektronikKelepceTakip.Core.Entities
{
    public class Victim : IEntity
    {
        public int Id { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;

        // Mağdur cihazının haritadaki son konumu
        public float X { get; set; }
        public float Y { get; set; }
        public DateTime LastSignalTime { get; set; } = DateTime.Now;

        // Bu mağdur için verilmiş tedbir kararları
        public List<ProtectionOrder> ProtectionOrders { get; set; } = new();

        public string FullName => $"{FirstName} {LastName}";
    }
}