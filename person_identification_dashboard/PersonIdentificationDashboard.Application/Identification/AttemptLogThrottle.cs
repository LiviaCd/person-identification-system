namespace PersonIdentificationDashboard.Application.Identification;

/// <summary>
/// Decides whether a sighting in a video session is worth a history row: at most one per person
/// per interval. All unrecognized faces share one slot, since they cannot be told apart.
/// Not thread-safe; each session uses its own instance from a single loop.
/// </summary>
public sealed class AttemptLogThrottle(TimeSpan interval)
{
    private readonly Dictionary<Guid, DateTimeOffset> _lastLoggedAt = [];

    public bool ShouldLog(Guid? personId, DateTimeOffset now)
    {
        var key = personId ?? Guid.Empty;
        if (_lastLoggedAt.TryGetValue(key, out var last) && now - last < interval)
        {
            return false;
        }

        _lastLoggedAt[key] = now;
        return true;
    }
}
