using PersonIdentificationSystem.Domain.Cameras;

namespace PersonIdentificationSystem.Presentation.Endpoints;

public sealed record RegisterCameraRequest(string Name, CameraKind Kind, string Address, string? Location, bool Monitored = false, double? Latitude = null, double? Longitude = null, Guid? ZoneId = null, CameraDirection? Direction = null);
