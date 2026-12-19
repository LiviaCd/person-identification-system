namespace PersonIdentificationDashboard.Contracts.Recognition;

/// <summary>A template enrolled before Recognition had its own database.</summary>
public sealed record ImportedTemplate(Guid Id, Guid PersonId, float[] Embedding, DateTimeOffset CreatedAtUtc, byte[]? Thumbnail);
