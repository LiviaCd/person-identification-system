using PersonIdentificationDashboard.Domain.Common;

namespace PersonIdentificationDashboard.Domain.Faces;

/// <summary>
/// One enrolled face embedding belonging to a person. A person can have several
/// templates (different angles, lighting) to make matching more robust.
/// </summary>
public sealed class FaceTemplate : Entity
{
    public Guid PersonId { get; private set; }

    public float[] Embedding { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    /// <summary>A small JPEG of the enrolled face, kept only to show it. Null for faces enrolled before it existed.</summary>
    public byte[]? Thumbnail { get; private set; }

    private FaceTemplate(Guid personId, float[] embedding, DateTimeOffset createdAtUtc, byte[]? thumbnail)
    {
        PersonId = personId;
        Embedding = embedding;
        CreatedAtUtc = createdAtUtc;
        Thumbnail = thumbnail;
    }

    /// <summary>Required by EF Core materialization.</summary>
    private FaceTemplate()
    {
        Embedding = [];
    }

    public static FaceTemplate Create(Guid personId, FaceEmbedding embedding, DateTimeOffset nowUtc, byte[]? thumbnail = null) =>
        new(personId, embedding.ToArray(), nowUtc, thumbnail is { Length: > 0 } ? thumbnail : null);

    /// <summary>Recreates a template that already exists elsewhere, keeping its identity.</summary>
    public static FaceTemplate Restore(
        Guid id, Guid personId, float[] embedding, DateTimeOffset createdAtUtc, byte[]? thumbnail) =>
        new(personId, FaceEmbedding.Create(embedding).ToArray(), createdAtUtc, thumbnail) { Id = id };

    public FaceEmbedding ToFaceEmbedding() => FaceEmbedding.Create(Embedding);
}
