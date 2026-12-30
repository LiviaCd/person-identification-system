using PersonIdentificationSystem.Domain.Cameras;

namespace PersonIdentificationSystem.Application.Patterns.Behavioral.Observer;

/// <summary>What observers are told. It holds no address, because that may hold a password.</summary>
public sealed record CameraChange(CameraChangeKind Kind, Guid CameraId, string Name, CameraKind CameraKind, CameraStatus Status);
