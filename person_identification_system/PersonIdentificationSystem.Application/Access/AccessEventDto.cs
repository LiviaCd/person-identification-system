using PersonIdentificationSystem.Domain.Access;
using PersonIdentificationSystem.Domain.Cameras;

namespace PersonIdentificationSystem.Application.Access;

/// <summary>An access event. <paramref name="LocalTime"/> is in the organization's time zone.</summary>
public sealed record AccessEventDto(
    Guid Id,
    DateTime LocalTime,
    string Camera,
    string Zone,
    CameraDirection? Direction,
    Guid? PersonId,
    string? PersonName,
    double Confidence,
    AccessDecision Decision,
    AccessDenialReason? Reason,
    bool HasImage);
