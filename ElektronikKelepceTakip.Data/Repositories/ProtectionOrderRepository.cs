using ElektronikKelepceTakip.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace ElektronikKelepceTakip.Data.Repositories
{
    public class ProtectionOrderRepository : Repository<ProtectionOrder>
    {
        // Listede yükümlünün ve mağdurun adı da görünsün
        protected override IQueryable<ProtectionOrder> Query(AppDbContext db) =>
            db.ProtectionOrders
                .Include(o => o.MonitoredPerson)
                .Include(o => o.Victim)
                .OrderByDescending(o => o.StartDate);
    }
}
