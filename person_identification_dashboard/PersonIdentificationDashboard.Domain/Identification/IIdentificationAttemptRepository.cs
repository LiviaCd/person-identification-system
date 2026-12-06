namespace PersonIdentificationDashboard.Domain.Identification;

public interface IIdentificationAttemptRepository
{
    void Add(IdentificationAttempt attempt);

    Task<IReadOnlyList<IdentificationAttempt>> GetPageAsync(int skip, int take, CancellationToken cancellationToken);

    Task<int> CountAsync(CancellationToken cancellationToken);
}
