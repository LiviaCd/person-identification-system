namespace PersonIdentificationSystem.Presentation.Endpoints;

/// <summary>Query string of the trace endpoint. Without dates it covers the last 24 hours.</summary>
public sealed record TraceRequest(DateTimeOffset? From = null, DateTimeOffset? To = null, double MinConfidence = 0.8);
