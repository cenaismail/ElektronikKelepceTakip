namespace ElektronikKelepceTakip.Core.Entities
{
    public class MonitoredPerson
    {
        public int Id { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string TcNo { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string PhotoPath { get; set; } = string.Empty;
    }
}