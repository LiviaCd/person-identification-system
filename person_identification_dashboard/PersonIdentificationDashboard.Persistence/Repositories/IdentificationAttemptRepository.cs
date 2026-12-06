using Microsoft.EntityFrameworkCore;
using PersonIdentificationDashboard.Domain.Identification;

namespace PersonIdentificationDashboard.Persistence.Repositories;

public sealed class IdentificationAttemptRepository(AppDbContext dbContext) : IIdentificationAttemptRepository
{
    public void Add(IdentificationAttempt attempt) => dbContext.IdentificationAttempts.Add(attempt);

    public async Task<IReadOnlyList<IdentificationAttempt>> GetPageAsync(
        int skip,
        int take,
        CancellationToken cancellationToken) =>
        await dbContext.IdentificationAttempts
            .OrderByDescending(a => a.AttemptedAtUtc)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);

    public Task<int> CountAsync(CancellationToken cancellationToken) =>
        dbContext.IdentificationAttempts.CountAsync(cancellationToken);
}
