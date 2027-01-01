using PersonIdentificationSystem.Domain.Common;
using PersonIdentificationSystem.Domain.Exceptions;
using PersonIdentificationSystem.Domain.Organizations;

namespace PersonIdentificationSystem.Domain.Access;

/// <summary>
/// The right of a person to be in a zone. Days, hours and dates are those of the organization's local time.
/// </summary>
public sealed class AccessGrant : Entity, IOrganizationOwned
{
    public Guid OrganizationId { get; private set; }

    public Guid PersonId { get; private set; }

    public Guid ZoneId { get; private set; }

    public AccessDays Days { get; private set; }

    /// <summary>Both hours are set, or neither, which means the whole day. An end before the start passes midnight.</summary>
    public TimeOnly? FromTime { get; private set; }

    public TimeOnly? ToTime { get; private set; }

    public DateOnly? ValidFrom { get; private set; }

    /// <summary>The last day the grant holds.</summary>
    public DateOnly? ValidUntil { get; private set; }

    /// <summary>Required by EF Core materialization.</summary>
    private AccessGrant()
    {
    }

    public static AccessGrant Create(
        Guid personId, Guid zoneId, AccessDays days,
        TimeOnly? fromTime, TimeOnly? toTime, DateOnly? validFrom, DateOnly? validUntil)
    {
        if (days == AccessDays.None || (days & ~AccessDays.All) != 0)
        {
            throw new DomainException("Choose at least one day.");
        }

        if ((fromTime is null) != (toTime is null))
        {
            throw new DomainException("Give both the start and the end hour, or neither.");
        }

        if (fromTime is not null && fromTime == toTime)
        {
            throw new DomainException("The start and the end hour must differ. Leave both empty for the whole day.");
        }

        if (validUntil < validFrom)
        {
            throw new DomainException("The grant cannot end before it starts.");
        }

        return new AccessGrant
        {
            PersonId = personId,
            ZoneId = zoneId,
            Days = days,
            FromTime = fromTime,
            ToTime = toTime,
            ValidFrom = validFrom,
            ValidUntil = validUntil,
        };
    }

    /// <summary>
    /// The day whose hours hold this moment, or null when none do. Hours that pass midnight belong to the
    /// day they start on. The end hour itself is outside.
    /// </summary>
    public DateOnly? ShiftDate(DateTime local)
    {
        var date = DateOnly.FromDateTime(local);
        var time = TimeOnly.FromDateTime(local);
        if (FromTime is { } from && ToTime is { } to)
        {
            if (from < to)
            {
                return time >= from && time < to && HasDay(date) ? date : null;
            }

            if (time < to)
            {
                date = date.AddDays(-1);
            }
            else if (time < from)
            {
                return null;
            }
        }

        return HasDay(date) ? date : null;
    }

    private bool HasDay(DateOnly date) => Days.HasFlag((AccessDays)(1 << (((int)date.DayOfWeek + 6) % 7)));
}
