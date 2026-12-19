namespace PersonIdentificationDashboard.Contracts.Recognition;

/// <summary>One enrolled face, without its embedding: embeddings never leave Recognition.</summary>
public sealed record EnrolledFace(Guid TemplateId, Guid PersonId, DateTimeOffset EnrolledAtUtc, byte[]? Thumbnail);
