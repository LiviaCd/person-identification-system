namespace PersonIdentificationDashboard.Contracts.Vision;

/// <summary>The queue Vision writes and the Dashboard reads. Both declare it the same way.</summary>
public static class SightingQueue
{
    public const string Name = "sightings";

    public const string DeadLetterName = "sightings.dead";

    public static Dictionary<string, object?> Arguments() => new()
    {
        ["x-dead-letter-exchange"] = string.Empty,
        ["x-dead-letter-routing-key"] = DeadLetterName,
    };
}
