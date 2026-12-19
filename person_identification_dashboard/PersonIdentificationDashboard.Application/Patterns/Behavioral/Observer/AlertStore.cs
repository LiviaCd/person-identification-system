using PersonIdentificationDashboard.Contracts.Alerts;

namespace PersonIdentificationDashboard.Application.Patterns.Behavioral.Observer;

/// <summary>Keeps the latest alerts in memory. Thread-safe. Cleared on restart.</summary>
public sealed class AlertStore : IAlertFeed
{
    private const int Capacity = 200;

    // Sightings closer together than this belong to the same alert.
    private static readonly TimeSpan SameAlert = TimeSpan.FromMinutes(5);

    private readonly Lock _gate = new();
    private readonly List<CaseAlert> _alerts = [];

    public void Report(ActiveCase activeCase, PersonIdentified identified)
    {
        lock (_gate)
        {
            var index = _alerts.FindIndex(a =>
                a.CaseId == activeCase.CaseId && a.Source == identified.Source && identified.At - a.LastSeenAt < SameAlert);

            if (index >= 0)
            {
                var alert = _alerts[index];
                _alerts[index] = alert with
                {
                    Confidence = Math.Max(alert.Confidence, identified.Confidence),
                    LastSeenAt = identified.At,
                    Sightings = alert.Sightings + 1,
                };
                return;
            }

            _alerts.Add(new CaseAlert(
                activeCase.CaseId, activeCase.Type, activeCase.ReferenceNumber, identified.PersonId, identified.FullName,
                identified.Confidence, identified.Source, identified.At, identified.At, 1));

            if (_alerts.Count > Capacity)
            {
                _alerts.RemoveAt(0);
            }
        }
    }

    public Task<IReadOnlyList<CaseAlert>> LatestAsync(CancellationToken cancellationToken) => Task.FromResult(Latest());

    /// <summary>The alerts, most recently seen first.</summary>
    public IReadOnlyList<CaseAlert> Latest()
    {
        lock (_gate)
        {
            return _alerts.OrderByDescending(a => a.LastSeenAt).ToList();
        }
    }
}
