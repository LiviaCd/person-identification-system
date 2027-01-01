using MediatR;
using PersonIdentificationSystem.Domain.Cameras;

namespace PersonIdentificationSystem.Application.Cameras.Commands.UpdateCamera;

/// <summary>Leave <paramref name="Kind"/> and <paramref name="Address"/> empty to keep the source; give both to change it. An empty <paramref name="Monitored"/> keeps the setting. The position is replaced: no coordinates clears it. No zone keeps the zone and the direction.</summary>
public sealed record UpdateCameraCommand(Guid CameraId, string Name, string? Location, CameraKind? Kind, string? Address, bool? Monitored = null, double? Latitude = null, double? Longitude = null, Guid? ZoneId = null, CameraDirection? Direction = null) : IRequest;
