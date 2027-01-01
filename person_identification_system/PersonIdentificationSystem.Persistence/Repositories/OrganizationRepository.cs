using Microsoft.EntityFrameworkCore;
using PersonIdentificationSystem.Domain.Organizations;

namespace PersonIdentificationSystem.Persistence.Repositories;

public sealed class OrganizationRepository(AppDbContext dbContext) : IOrganizationRepository
{
    public Task<Organization?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Organizations.FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Organization>> GetAllAsync(CancellationToken cancellationToken) =>
        await dbContext.Organizations.AsNoTracking().OrderBy(o => o.Name).ToListAsync(cancellationToken);

    public Task<bool> NameExistsAsync(string name, CancellationToken cancellationToken)
    {
        var lower = name.Trim().ToLower();
        return dbContext.Organizations.AnyAsync(o => o.Name.ToLower() == lower, cancellationToken);
    }

    public void Add(Organization organization) => dbContext.Organizations.Add(organization);
}
