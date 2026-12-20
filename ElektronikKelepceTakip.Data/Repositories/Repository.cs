using ElektronikKelepceTakip.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace ElektronikKelepceTakip.Data.Repositories
{
    // Tüm tablolar için tek bir generic veri erişim sınıfı.
    // Özel ihtiyacı olan tablolar bundan türer ve Query metodunu ezer.
    public class Repository<T> : IRepository<T> where T : class, IEntity
    {
        // Alt sınıflar ilişkili tabloları da yüklemek için ezer (Include)
        protected virtual IQueryable<T> Query(AppDbContext db) => db.Set<T>();

        public virtual List<T> GetAll()
        {
            using var db = new AppDbContext();
            return Query(db).AsNoTracking().ToList();
        }

        public virtual void Add(T entity)
        {
            using var db = new AppDbContext();
            // Sadece bu kayıt eklensin; bağlı nesneler (örneğin suç türü) yeniden eklenmesin
            db.Entry(entity).State = EntityState.Added;
            db.SaveChanges();
        }

        public virtual void Update(T entity)
        {
            using var db = new AppDbContext();
            db.Entry(entity).State = EntityState.Modified;
            db.SaveChanges();
        }

        public virtual void Delete(int id)
        {
            using var db = new AppDbContext();
            var entity = db.Set<T>().Find(id);
            if (entity == null)
                return;

            db.Set<T>().Remove(entity);
            db.SaveChanges();
        }
    }
}
