using ElektronikKelepceTakip.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace ElektronikKelepceTakip.Data.Repositories
{
    public class RestrictedZoneRepository : Repository<RestrictedZone>
    {
        // Bölgenin hangi suç türlerine yasak olduğu da yüklensin (çoka çok ilişki)
        protected override IQueryable<RestrictedZone> Query(AppDbContext db) =>
            db.RestrictedZones
                .Include(z => z.ZoneCrimeRules)
                .ThenInclude(r => r.CrimeType)
                .OrderBy(z => z.Name);

        // Bölgenin yasak olduğu suç türlerini baştan yazar
        public void SetCrimeTypes(int zoneId, IEnumerable<int> crimeTypeIds)
        {
            using var db = new AppDbContext();
            db.ZoneCrimeRules.RemoveRange(db.ZoneCrimeRules.Where(r => r.RestrictedZoneId == zoneId));
            db.ZoneCrimeRules.AddRange(crimeTypeIds.Select(id => new ZoneCrimeRule { RestrictedZoneId = zoneId, CrimeTypeId = id }));
            db.SaveChanges();
        }
    }
}
