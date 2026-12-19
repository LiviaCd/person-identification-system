namespace PersonIdentificationDashboard.Contracts.Alerts;

/// <summary>The queue both sides declare. They must agree, or the broker refuses the second one.</summary>
public static class AlertQueue
{
    public const string Name = "alerts";

    /// <summary>Where messages that cannot be read end up.</summary>
    public const string DeadLetterName = "alerts.dead";

    public const string SightingType = nameof(AlertSighting);

    public const string PersonDeletedType = nameof(PersonDeleted);

    public static Dictionary<string, object?> Arguments() => new()
    {
        ["x-dead-letter-exchange"] = string.Empty,
        ["x-dead-letter-routing-key"] = DeadLetterName,
    };
}
