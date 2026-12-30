namespace PersonIdentificationSystem.Domain.Identification;

public interface IIdentificationAttemptRepository
{
    void Add(IdentificationAttempt attempt);

    Task<IReadOnlyList<IdentificationAttempt>> GetPageAsync(int skip, int take, CancellationToken cancellationToken);

    Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken);

    Task<int> CountAsync(CancellationToken cancellationToken);

    /// <summary>All attempts made at or after the given moment, oldest first.</summary>
    Task<IReadOnlyList<IdentificationAttempt>> GetSinceAsync(DateTimeOffset sinceUtc, CancellationToken cancellationToken);

    /// <summary>Matched attempts of one person made by a camera between two moments, oldest first.</summary>
    Task<IReadOnlyList<IdentificationAttempt>> GetCameraMatchesAsync(
        Guid personId,
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        CancellationToken cancellationToken);
}
