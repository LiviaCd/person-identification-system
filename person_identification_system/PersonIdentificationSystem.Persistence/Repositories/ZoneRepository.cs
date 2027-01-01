using Microsoft.EntityFrameworkCore;
using PersonIdentificationSystem.Domain.Access;

namespace PersonIdentificationSystem.Persistence.Repositories;

public sealed class ZoneRepository(AppDbContext dbContext) : IZoneRepository
{
    public Task<Zone?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Zones.FirstOrDefaultAsync(z => z.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Zone>> GetAllAsync(CancellationToken cancellationToken) =>
        await dbContext.Zones.AsNoTracking().OrderBy(z => z.Name).ToListAsync(cancellationToken);

    public Task<bool> NameExistsAsync(string name, Guid? parentZoneId, CancellationToken cancellationToken)
    {
        var lower = name.Trim().ToLower();
        return dbContext.Zones.AnyAsync(z => z.ParentZoneId == parentZoneId && z.Name.ToLower() == lower, cancellationToken);
    }

    public async Task<bool> IsUsedAsync(Guid id, CancellationToken cancellationToken) =>
        await dbContext.Zones.AnyAsync(z => z.ParentZoneId == id, cancellationToken)
        || await dbContext.Cameras.AnyAsync(c => c.ZoneId == id, cancellationToken);

    public void Add(Zone zone) => dbContext.Zones.Add(zone);

    public void Remove(Zone zone) => dbContext.Zones.Remove(zone);
}
