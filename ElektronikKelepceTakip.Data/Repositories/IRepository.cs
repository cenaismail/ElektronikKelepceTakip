using ElektronikKelepceTakip.Core.Entities;

namespace ElektronikKelepceTakip.Data.Repositories
{
    // Her tablo için aynı temel işlemler: listele, ekle, güncelle, sil
    public interface IRepository<T> where T : class, IEntity
    {
        List<T> GetAll();
        void Add(T entity);
        void Update(T entity);
        void Delete(int id);
    }
}
