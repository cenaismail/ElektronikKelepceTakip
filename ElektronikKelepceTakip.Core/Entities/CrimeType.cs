namespace ElektronikKelepceTakip.Core.Entities
{
    public class CrimeType : IEntity
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;

        // Bu suç türündeki izlenen kişiler (bire-çok ilişki)
        public List<MonitoredPerson> MonitoredPersons { get; set; } = new();

        public List<ZoneCrimeRule> ZoneCrimeRules { get; set; } = new();
    }
}