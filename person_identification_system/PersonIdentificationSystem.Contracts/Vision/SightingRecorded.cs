namespace PersonIdentificationSystem.Contracts.Vision;

/// <summary>
/// Message: a camera saw a face worth a history row. <paramref name="PersonId"/> is null for a face
/// that matches nobody. <paramref name="Id"/> makes a second delivery recognizable.
/// <paramref name="CameraId"/> is the registered camera the face was seen by; null for a source nobody registered.
/// </summary>
public sealed record SightingRecorded(Guid Id, Guid? PersonId, double Confidence, DateTimeOffset At, string Camera, Guid? CameraId = null, Guid OrganizationId = default);
