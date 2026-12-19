namespace PersonIdentificationDashboard.Contracts.Alerts;

/// <summary>The alerts, as the Dashboard reads them.</summary>
public interface IAlertFeed
{
    /// <summary>Most recently seen first.</summary>
    Task<IReadOnlyList<CaseAlert>> LatestAsync(CancellationToken cancellationToken);
}
