using Microsoft.EntityFrameworkCore;
using PersonIdentificationDashboard.Domain.Cases;

namespace PersonIdentificationDashboard.Persistence.Repositories;

public sealed class CaseFileRepository(AppDbContext dbContext) : ICaseFileRepository
{
    public async Task<IReadOnlyList<CaseFile>> GetByPersonAsync(Guid personId, CancellationToken cancellationToken) =>
        await dbContext.CaseFiles
            .Where(c => c.PersonId == personId)
            .OrderByDescending(c => c.CreatedAtUtc)
            .ToListAsync(cancellationToken);

    public void Add(CaseFile caseFile) => dbContext.CaseFiles.Add(caseFile);
}
