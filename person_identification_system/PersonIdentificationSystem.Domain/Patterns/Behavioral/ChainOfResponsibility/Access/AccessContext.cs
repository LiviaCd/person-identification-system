using PersonIdentificationSystem.Domain.Access;

namespace PersonIdentificationSystem.Domain.Patterns.Behavioral.ChainOfResponsibility.Access;

/// <summary>What the rules decide on. Each handler may narrow <see cref="Grants"/> for the ones after it.</summary>
public sealed class AccessContext
{
    public required Guid? PersonId { get; init; }

    /// <summary>The face was in view but could not be identified at all.</summary>
    public bool FaceHidden { get; init; }

    public required double Confidence { get; init; }

    public required double MinimumConfidence { get; init; }

    /// <summary>The time of the sighting in the organization's time zone.</summary>
    public required DateTime LocalTime { get; init; }

    /// <summary>The zone of the camera and the zones it is part of.</summary>
    public required IReadOnlyCollection<Guid> ZoneIds { get; init; }

    /// <summary>The grants of the person that may still allow the entry.</summary>
    public required IReadOnlyList<AccessGrant> Grants { get; set; }

    /// <summary>Why the entry is refused; null when it is allowed.</summary>
    public AccessDenialReason? Refusal { get; set; }
}
