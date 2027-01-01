using PersonIdentificationSystem.Domain.Organizations;
using PersonIdentificationSystem.Domain.Common;
using PersonIdentificationSystem.Domain.Exceptions;

namespace PersonIdentificationSystem.Domain.Persons;

public sealed class Person : Entity, IOrganizationOwned
{
    public Guid OrganizationId { get; private set; }

    public string FullName { get; private set; }

    public string? ExternalReference { get; private set; }

    public DateOnly? DateOfBirth { get; private set; }

    public Gender? Gender { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    /// <summary>A JPEG of the face, kept only to show who this is. Never used for recognition.</summary>
    public byte[]? Avatar { get; private set; }

    private Person(string fullName, string? externalReference, DateTimeOffset createdAtUtc)
    {
        FullName = fullName;
        ExternalReference = externalReference;
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>Required by EF Core materialization.</summary>
    private Person()
    {
        FullName = string.Empty;
    }

    public static Person Register(string fullName, string? externalReference, DateTimeOffset nowUtc)
    {
        if (string.IsNullOrWhiteSpace(fullName))
        {
            throw new DomainException("A person requires a non-empty full name.");
        }

        return new Person(fullName.Trim(), externalReference?.Trim(), nowUtc);
    }

    public void Rename(string fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName))
        {
            throw new DomainException("A person requires a non-empty full name.");
        }

        FullName = fullName.Trim();
    }

    /// <summary>An empty reference removes it.</summary>
    public void ChangeExternalReference(string? externalReference) =>
        ExternalReference = string.IsNullOrWhiteSpace(externalReference) ? null : externalReference.Trim();

    /// <summary>Both are optional: null means not known.</summary>
    public void ChangeDemographics(DateOnly? dateOfBirth, Gender? gender)
    {
        DateOfBirth = dateOfBirth;
        Gender = gender;
    }

    /// <summary>For when the face in the picture was deleted: the next picture, or none.</summary>
    public void ReplaceAvatar(byte[]? avatar) => Avatar = avatar is { Length: > 0 } ? avatar : null;

    /// <summary>Keeps the picture of the newest enrolled face. An empty one changes nothing.</summary>
    public void SetAvatar(byte[]? avatar)
    {
        if (avatar is { Length: > 0 })
        {
            Avatar = avatar;
        }
    }
}
