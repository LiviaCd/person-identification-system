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

    private FaceTemplate(Guid personId, float[] embedding, DateTimeOffset createdAtUtc)
    {
        PersonId = personId;
        Embedding = embedding;
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>Required by EF Core materialization.</summary>
    private FaceTemplate()
    {
        Embedding = [];
    }

    public static FaceTemplate Create(Guid personId, FaceEmbedding embedding, DateTimeOffset nowUtc) =>
        new(personId, embedding.ToArray(), nowUtc);

    public FaceEmbedding ToFaceEmbedding() => FaceEmbedding.Create(Embedding);
}
