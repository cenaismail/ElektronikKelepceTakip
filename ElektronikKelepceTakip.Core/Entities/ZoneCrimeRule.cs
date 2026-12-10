namespace ElektronikKelepceTakip.Core.Entities
{
    public class ZoneCrimeRule
    {
        public int Id { get; set; }

        public int CrimeTypeId { get; set; }
        public CrimeType CrimeType { get; set; } = null!;

        public int RestrictedZoneId { get; set; }
        public RestrictedZone RestrictedZone { get; set; } = null!;
    }
}