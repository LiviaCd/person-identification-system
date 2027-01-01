using PersonIdentificationSystem.Domain.Common;
using PersonIdentificationSystem.Domain.Exceptions;
using PersonIdentificationSystem.Domain.Organizations;

namespace PersonIdentificationSystem.Domain.Access;

/// <summary>A place of an organization that access is given to: a building, a floor of it, or a compartment of a floor.</summary>
public sealed class Zone : Entity, IOrganizationOwned
{
    public const int MaxName = 100;

    public Guid OrganizationId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public ZoneKind Kind { get; private set; }

    public Guid? ParentZoneId { get; private set; }

    /// <summary>Required by EF Core materialization.</summary>
    private Zone()
    {
    }

    public static Zone Create(string name, ZoneKind kind, Zone? parent)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > MaxName)
        {
            throw new DomainException($"A zone needs a name of at most {MaxName} characters.");
        }

        var expected = kind switch
        {
            ZoneKind.Building => (ZoneKind?)null,
            ZoneKind.Floor => ZoneKind.Building,
            ZoneKind.Compartment => ZoneKind.Floor,
            _ => throw new DomainException("Unknown kind of zone."),
        };

        if (parent?.Kind != expected)
        {
            throw new DomainException(expected is null
                ? "A building is not part of another zone."
                : $"A {kind.ToString().ToLowerInvariant()} must be part of a {expected.ToString()!.ToLowerInvariant()}.");
        }

        return new Zone { Name = name.Trim(), Kind = kind, ParentZoneId = parent?.Id };
    }
}
