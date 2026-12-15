using PersonIdentificationDashboard.Domain.Common;
using PersonIdentificationDashboard.Domain.Exceptions;
using PersonIdentificationDashboard.Domain.Faces;

namespace PersonIdentificationDashboard.Domain.Persons;

public sealed class Person : Entity
{
    private readonly List<FaceTemplate> _faceTemplates = [];

    public string FullName { get; private set; }

    public string? ExternalReference { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    /// <summary>A small JPEG of the face, kept only to show who this is. Never used for recognition.</summary>
    public byte[]? Avatar { get; private set; }

    public IReadOnlyCollection<FaceTemplate> FaceTemplates => _faceTemplates;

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

    /// <param name="avatar">A small picture of the face. The newest one replaces the previous.</param>
    public FaceTemplate EnrollFace(FaceEmbedding embedding, DateTimeOffset nowUtc, byte[]? avatar = null)
    {
        var template = FaceTemplate.Create(Id, embedding, nowUtc, avatar);
        _faceTemplates.Add(template);

        if (avatar is { Length: > 0 })
        {
            Avatar = avatar;
        }

        return template;
    }
}
