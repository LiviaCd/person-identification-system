namespace PersonIdentificationDashboard.Application.Persons;

/// <summary>One enrolled face of a person. <paramref name="Thumbnail"/> is null for faces enrolled before pictures were kept.</summary>
public sealed record FaceTemplateDto(Guid Id, DateTimeOffset EnrolledAtUtc, byte[]? Thumbnail);
