namespace PersonIdentificationSystem.Domain.Tracing;

/// <summary>One moment a camera recognized a person. <paramref name="CameraId"/> is set when the camera is a registered one.</summary>
public sealed record Sighting(Guid PersonId, string Camera, DateTimeOffset At, double Confidence, Guid? CameraId = null);
