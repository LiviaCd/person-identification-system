using PersonIdentificationSystem.Domain.Organizations;
using PersonIdentificationSystem.Domain.Common;

namespace PersonIdentificationSystem.Domain.Cases;

/// <summary>
/// Why a person is being searched for. Created only through
/// <see cref="Patterns.Creational.Builder.CaseFileBuilder"/>, which checks the rules.
/// </summary>
public sealed class CaseFile : Entity, IOrganizationOwned
{
    public Guid OrganizationId { get; private set; }

    public Guid PersonId { get; internal init; }

    public CaseType Type { get; internal init; }

    public string Institution { get; internal init; } = string.Empty;

    public string? ReferenceNumber { get; internal init; }

    public string? Description { get; internal init; }

    public string? LastSeenLocation { get; internal init; }

    public DateTimeOffset? LastSeenAtUtc { get; internal init; }

    public DateTimeOffset? ValidUntilUtc { get; internal init; }

    public DateTimeOffset CreatedAtUtc { get; internal init; }

    internal CaseFile()
    {
    }
}
