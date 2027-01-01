using PersonIdentificationSystem.Domain.Cameras;

namespace PersonIdentificationSystem.Application.Cameras;

/// <summary>A camera as shown to clients. <paramref name="Source"/> is the safe label, never the address with its password.</summary>
public sealed record CameraDto(
    Guid Id,
    string Name,
    CameraKind Kind,
    string Source,
    bool HasCredentials,
    string? Location,
    double? Latitude,
    double? Longitude,
    CameraStatus Status,
    bool Monitored,
    string? LastError,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset StatusChangedAtUtc,
    Guid? ZoneId = null,
    CameraDirection? Direction = null)
{
    public static CameraDto From(Camera camera) => new(
        camera.Id,
        camera.Name,
        camera.Kind,
        camera.Label,
        camera.HasCredentials,
        camera.Location,
        camera.Latitude,
        camera.Longitude,
        camera.Status,
        camera.Monitored,
        camera.LastError,
        camera.CreatedAtUtc,
        camera.StatusChangedAtUtc,
        camera.ZoneId,
        camera.Direction);
}
