using Microsoft.EntityFrameworkCore;
using PersonIdentificationSystem.Domain.Access;

namespace PersonIdentificationSystem.Persistence.Repositories;

public sealed class AccessGrantRepository(AppDbContext dbContext) : IAccessGrantRepository
{
    public Task<AccessGrant?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.AccessGrants.FirstOrDefaultAsync(g => g.Id == id, cancellationToken);

    public async Task<IReadOnlyList<AccessGrant>> GetByPersonAsync(Guid personId, CancellationToken cancellationToken) =>
        await dbContext.AccessGrants.AsNoTracking().Where(g => g.PersonId == personId).ToListAsync(cancellationToken);

    public void Add(AccessGrant grant) => dbContext.AccessGrants.Add(grant);

    public void Remove(AccessGrant grant) => dbContext.AccessGrants.Remove(grant);
}
