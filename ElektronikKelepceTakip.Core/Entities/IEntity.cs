namespace ElektronikKelepceTakip.Core.Entities
{
    // Veritabanında Id'si olan tüm varlıkların ortak sözleşmesi.
    // Generic repository ve generic sayfalar bu arayüz sayesinde her tabloyla çalışabilir.
    public interface IEntity
    {
        int Id { get; }
    }
}
