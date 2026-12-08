using PersonIdentificationDashboard.Domain.Cases;
using PersonIdentificationDashboard.Domain.Exceptions;

namespace PersonIdentificationDashboard.Domain.Patterns.Creational.Builder;

/// <summary>
/// Builder: a case file has a few required values and many optional ones, with rules that depend
/// on its type. The values are gathered step by step and checked together by <see cref="Build"/>.
/// </summary>
public sealed class CaseFileBuilder
{
    private readonly Guid _personId;
    private readonly CaseType _type;
    private readonly string _institution;
    private string? _referenceNumber;
    private string? _description;
    private string? _lastSeenLocation;
    private DateTimeOffset? _lastSeenAtUtc;
    private DateTimeOffset? _validUntilUtc;

    private CaseFileBuilder(Guid personId, CaseType type, string institution)
    {
        _personId = personId;
        _type = type;
        _institution = institution;
    }

    public static CaseFileBuilder ForMissingPerson(Guid personId, string institution) =>
        new(personId, CaseType.Missing, institution);

    public static CaseFileBuilder ForWantedPerson(Guid personId, string institution) =>
        new(personId, CaseType.Wanted, institution);

    public CaseFileBuilder WithReferenceNumber(string? referenceNumber)
    {
        _referenceNumber = Clean(referenceNumber);
        return this;
    }

    public CaseFileBuilder WithDescription(string? description)
    {
        _description = Clean(description);
        return this;
    }

    public CaseFileBuilder LastSeen(string? location, DateTimeOffset? atUtc)
    {
        _lastSeenLocation = Clean(location);
        _lastSeenAtUtc = atUtc;
        return this;
    }

    public CaseFileBuilder ValidUntil(DateTimeOffset? validUntilUtc)
    {
        _validUntilUtc = validUntilUtc;
        return this;
    }

    public CaseFile Build(DateTimeOffset nowUtc)
    {
        Require(_personId != Guid.Empty, "A case requires a person.");
        Require(!string.IsNullOrWhiteSpace(_institution), "A case requires an institution.");
        Require(_type != CaseType.Wanted || _referenceNumber is not null,
            "A wanted person case requires a reference number.");
        Require(_type != CaseType.Missing || (_lastSeenLocation is not null && _lastSeenAtUtc is not null),
            "A missing person case requires where and when the person was last seen.");
        Require(_lastSeenAtUtc is null || _lastSeenAtUtc <= nowUtc, "The last sighting cannot be in the future.");
        Require(_validUntilUtc is null || _validUntilUtc > nowUtc, "The validity date must be in the future.");

        return new CaseFile
        {
            PersonId = _personId,
            Type = _type,
            Institution = _institution.Trim(),
            ReferenceNumber = _referenceNumber,
            Description = _description,
            LastSeenLocation = _lastSeenLocation,
            LastSeenAtUtc = _lastSeenAtUtc,
            ValidUntilUtc = _validUntilUtc,
            CreatedAtUtc = nowUtc,
        };
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new DomainException(message);
        }
    }
}
