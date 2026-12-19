namespace PersonIdentificationDashboard.Infrastructure.Messaging;

/// <summary>Configuration section "Alerts": where the service is and the key it expects.</summary>
public sealed class AlertsApiOptions
{
    public string? Url { get; set; }

    public string? ApiKey { get; set; }
}
