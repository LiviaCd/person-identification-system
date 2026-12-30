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
    CameraStatus Status,
    string? LastError,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset StatusChangedAtUtc)
{
    public static CameraDto From(Camera camera) => new(
        camera.Id,
        camera.Name,
        camera.Kind,
        camera.Label,
        camera.HasCredentials,
        camera.Location,
        camera.Status,
        camera.LastError,
        camera.CreatedAtUtc,
        camera.StatusChangedAtUtc);
}
