using PersonIdentificationSystem.Domain.Cameras;
using PersonIdentificationSystem.Domain.Common;
using PersonIdentificationSystem.Domain.Organizations;

namespace PersonIdentificationSystem.Domain.Access;

/// <summary>
/// Someone seen by a camera of a zone, and whether they may be there. The names of the camera and of the
/// zone are copied, so the record stays readable after either is removed.
/// </summary>
public sealed class AccessEvent : Entity, IOrganizationOwned
{
    public Guid OrganizationId { get; private set; }

    public Guid CameraId { get; private set; }

    public string Camera { get; private set; } = string.Empty;

    public Guid ZoneId { get; private set; }

    public string Zone { get; private set; } = string.Empty;

    public CameraDirection? Direction { get; private set; }

    /// <summary>Null for a face that matches nobody.</summary>
    public Guid? PersonId { get; private set; }

    public double Confidence { get; private set; }

    public DateTimeOffset AtUtc { get; private set; }

    public AccessDecision Decision { get; private set; }

    public AccessDenialReason? Reason { get; private set; }

    /// <summary>Required by EF Core materialization.</summary>
    private AccessEvent()
    {
    }

    public static AccessEvent Record(
        Guid id, Guid cameraId, string camera, Guid zoneId, string zone, CameraDirection? direction,
        Guid? personId, double confidence, DateTimeOffset atUtc, AccessDenialReason? refusal) => new()
    {
        Id = id,
        CameraId = cameraId,
        Camera = camera,
        ZoneId = zoneId,
        Zone = zone,
        Direction = direction,
        PersonId = personId,
        Confidence = confidence,
        AtUtc = atUtc,
        Decision = refusal is null ? AccessDecision.Allowed : AccessDecision.Denied,
        Reason = refusal,
    };
}
