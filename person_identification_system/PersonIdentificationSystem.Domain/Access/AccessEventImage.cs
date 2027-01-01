using PersonIdentificationSystem.Domain.Common;
using PersonIdentificationSystem.Domain.Organizations;

namespace PersonIdentificationSystem.Domain.Access;

/// <summary>
/// The face of an unknown person, kept apart from the event so that lists do not load it. It is biometric
/// data of someone who never registered: removed after the period of the organization. Has the id of its event.
/// </summary>
public sealed class AccessEventImage : Entity, IOrganizationOwned
{
    public const int MaxBytes = 200_000;

    public Guid OrganizationId { get; private set; }

    public byte[] Jpeg { get; private set; } = [];

    public DateTimeOffset AtUtc { get; private set; }

    /// <summary>Required by EF Core materialization.</summary>
    private AccessEventImage()
    {
    }

    public static AccessEventImage? For(AccessEvent accessEvent, byte[]? jpeg) =>
        accessEvent.PersonId is null && jpeg is { Length: > 0 and <= MaxBytes }
            ? new AccessEventImage { Id = accessEvent.Id, Jpeg = jpeg, AtUtc = accessEvent.AtUtc }
            : null;
}
