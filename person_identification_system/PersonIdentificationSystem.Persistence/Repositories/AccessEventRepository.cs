using Microsoft.EntityFrameworkCore;
using PersonIdentificationSystem.Domain.Access;

namespace PersonIdentificationSystem.Persistence.Repositories;

public sealed class AccessEventRepository(AppDbContext dbContext) : IAccessEventRepository
{
    public async Task<IReadOnlyList<AccessEvent>> GetPageAsync(int skip, int take, CancellationToken cancellationToken) =>
        await dbContext.AccessEvents.AsNoTracking()
            .OrderByDescending(e => e.AtUtc)
            .ThenBy(e => e.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);

    public Task<int> CountAsync(CancellationToken cancellationToken) => dbContext.AccessEvents.CountAsync(cancellationToken);

    public async Task<IReadOnlySet<Guid>> WithImageAsync(IReadOnlyCollection<Guid> eventIds, CancellationToken cancellationToken) =>
        (await dbContext.AccessEventImages
            .Where(i => eventIds.Contains(i.Id))
            .Select(i => i.Id)
            .ToListAsync(cancellationToken))
        .ToHashSet();

    public Task<byte[]?> GetImageAsync(Guid eventId, CancellationToken cancellationToken) =>
        dbContext.AccessEventImages
            .Where(i => i.Id == eventId)
            .Select(i => (byte[]?)i.Jpeg)
            .FirstOrDefaultAsync(cancellationToken);

    public void Add(AccessEvent accessEvent, AccessEventImage? image)
    {
        dbContext.AccessEvents.Add(accessEvent);
        if (image is not null)
        {
            dbContext.AccessEventImages.Add(image);
        }
    }

    public Task<int> DeleteImagesBeforeAsync(Guid organizationId, DateTimeOffset before, CancellationToken cancellationToken) =>
        dbContext.AccessEventImages
            .IgnoreQueryFilters()
            .Where(i => i.OrganizationId == organizationId && i.AtUtc < before)
            .ExecuteDeleteAsync(cancellationToken);
}
