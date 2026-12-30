using PersonIdentificationSystem.Domain.Cameras;

namespace PersonIdentificationSystem.Presentation.Endpoints;

/// <summary>Leave Kind and Address out to keep the source; give both to change it.</summary>
public sealed record UpdateCameraRequest(string Name, string? Location, CameraKind? Kind, string? Address);
