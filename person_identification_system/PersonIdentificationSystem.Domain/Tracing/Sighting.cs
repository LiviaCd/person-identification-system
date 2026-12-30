namespace PersonIdentificationSystem.Domain.Tracing;

/// <summary>One moment a camera recognized a person.</summary>
public sealed record Sighting(Guid PersonId, string Camera, DateTimeOffset At, double Confidence);
