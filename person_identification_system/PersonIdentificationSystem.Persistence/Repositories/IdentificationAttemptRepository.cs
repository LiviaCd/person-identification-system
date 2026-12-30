using Microsoft.EntityFrameworkCore;
using PersonIdentificationSystem.Domain.Identification;

namespace PersonIdentificationSystem.Persistence.Repositories;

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

    public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.IdentificationAttempts.AnyAsync(a => a.Id == id, cancellationToken);

    public Task<int> CountAsync(CancellationToken cancellationToken) =>
        dbContext.IdentificationAttempts.CountAsync(cancellationToken);

    public async Task<IReadOnlyList<IdentificationAttempt>> GetSinceAsync(
        DateTimeOffset sinceUtc,
        CancellationToken cancellationToken) =>
        await dbContext.IdentificationAttempts
            .AsNoTracking()
            .Where(a => a.AttemptedAtUtc >= sinceUtc)
            .OrderBy(a => a.AttemptedAtUtc)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<IdentificationAttempt>> GetCameraMatchesAsync(
        Guid personId,
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        CancellationToken cancellationToken) =>
        await dbContext.IdentificationAttempts
            .AsNoTracking()
            .Where(a => a.MatchedPersonId == personId
                && a.Camera != null
                && a.AttemptedAtUtc >= fromUtc
                && a.AttemptedAtUtc <= toUtc)
            .OrderBy(a => a.AttemptedAtUtc)
            .ToListAsync(cancellationToken);
}
