namespace PersonIdentificationDashboard.Infrastructure.Recognition;

/// <summary>Configuration section "Recognition": where the service is and the key it expects.</summary>
public sealed class RecognitionApiOptions
{
    public string? Url { get; set; }

    public string? ApiKey { get; set; }
}
