using PersonIdentificationDashboard.Domain.Common;
using PersonIdentificationDashboard.Domain.Exceptions;

namespace PersonIdentificationDashboard.Domain.Persons;

public sealed class Person : Entity
{
    public string FullName { get; private set; }

    public string? ExternalReference { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    /// <summary>A small JPEG of the face, kept only to show who this is. Never used for recognition.</summary>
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

    /// <summary>Keeps the picture of the newest enrolled face. An empty one changes nothing.</summary>
    public void SetAvatar(byte[]? avatar)
    {
        if (avatar is { Length: > 0 })
        {
            Avatar = avatar;
        }
    }
}
