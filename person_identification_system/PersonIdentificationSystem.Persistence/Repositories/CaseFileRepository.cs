using Microsoft.EntityFrameworkCore;
using PersonIdentificationSystem.Domain.Cases;

namespace PersonIdentificationSystem.Persistence.Repositories;

public sealed class CaseFileRepository(AppDbContext dbContext) : ICaseFileRepository
{
    public async Task<IReadOnlyList<CaseFile>> GetByPersonAsync(Guid personId, CancellationToken cancellationToken) =>
        await dbContext.CaseFiles
            .Where(c => c.PersonId == personId)
            .OrderByDescending(c => c.CreatedAtUtc)
            .ToListAsync(cancellationToken);

    public void Add(CaseFile caseFile) => dbContext.CaseFiles.Add(caseFile);
}
