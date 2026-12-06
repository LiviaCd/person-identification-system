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

    public FaceTemplate EnrollFace(FaceEmbedding embedding, DateTimeOffset nowUtc)
    {
        var template = FaceTemplate.Create(Id, embedding, nowUtc);
        _faceTemplates.Add(template);
        return template;
    }
}
