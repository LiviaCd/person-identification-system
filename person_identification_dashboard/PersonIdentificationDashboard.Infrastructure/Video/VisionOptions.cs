namespace PersonIdentificationDashboard.Infrastructure.Video;

/// <summary>Configuration section "Vision": where the service is and the key both sides use.</summary>
public sealed class VisionOptions
{
    public string? Url { get; set; }

    public string? ApiKey { get; set; }
}
