namespace PersonIdentificationDashboard.Contracts.Alerts;

/// <summary>What Alerts needs to know about cases, which the Dashboard owns.</summary>
public interface IActiveCaseProvider
{
    /// <summary>The cases of a person that have not expired at <paramref name="at"/>.</summary>
    Task<IReadOnlyList<ActiveCase>> GetActiveAsync(Guid personId, DateTimeOffset at, CancellationToken cancellationToken);
}
