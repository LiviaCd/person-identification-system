using PersonIdentificationSystem.Domain.Cameras;
using PersonIdentificationSystem.Domain.Organizations;

namespace PersonIdentificationSystem.Application.Patterns.Behavioral.Strategy.Sighting;

/// <summary>
/// Someone seen. <paramref name="Camera"/> is null for a photo or a source nobody registered;
/// <paramref name="PersonId"/> is null for a face that matches nobody.
/// </summary>
public sealed record SightingContext(
    Organization? Organization,
    Camera? Camera,
    Guid SightingId,
    Guid? PersonId,
    string? PersonName,
    double Confidence,
    DateTimeOffset At,
    string Source,
    string? CameraName = null,
    byte[]? FaceImage = null,
    bool FaceHidden = false);
