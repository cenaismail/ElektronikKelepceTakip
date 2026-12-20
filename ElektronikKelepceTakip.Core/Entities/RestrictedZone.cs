namespace ElektronikKelepceTakip.Core.Entities
{
    public abstract class RestrictedZone : IEntity
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;

        // Hangi suç türlerine yasak olduğu (çoka çok)
        public List<ZoneCrimeRule> ZoneCrimeRules { get; set; } = new();

        // Her alt sınıf kendi şekline göre hesaplar.
        // Nokta bölgenin içindeyse 0, dışındaysa bölgenin kenarına olan mesafe.
        public abstract float DistanceFrom(float x, float y);

        // Tüm alt sınıflar için ortak: mesafe 0 ise içeridedir.
        public bool Contains(float x, float y) => DistanceFrom(x, y) <= 0;
    }
}