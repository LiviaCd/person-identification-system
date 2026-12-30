using PersonIdentificationSystem.Domain.Cameras;

namespace PersonIdentificationSystem.Presentation.Endpoints;

/// <summary>Leave Kind and Address out to keep the source; give both to change it. Leave Monitored out to keep it. The position is replaced: leave Latitude and Longitude out to clear it.</summary>
public sealed record UpdateCameraRequest(string Name, string? Location, CameraKind? Kind, string? Address, bool? Monitored = null, double? Latitude = null, double? Longitude = null);
