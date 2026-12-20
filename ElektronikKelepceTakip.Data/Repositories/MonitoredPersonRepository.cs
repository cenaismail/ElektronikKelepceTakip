using ElektronikKelepceTakip.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace ElektronikKelepceTakip.Data.Repositories
{
    public class MonitoredPersonRepository : Repository<MonitoredPerson>
    {
        // Listede suç türünün adı da görünsün
        protected override IQueryable<MonitoredPerson> Query(AppDbContext db) =>
            db.MonitoredPersons.Include(p => p.CrimeType).OrderBy(p => p.FirstName);
    }
}
