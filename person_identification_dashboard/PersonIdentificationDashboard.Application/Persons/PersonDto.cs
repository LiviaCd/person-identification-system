// EnrolledFaceCount is null when the Recognition service cannot be asked.
namespace PersonIdentificationDashboard.Application.Persons;

public sealed record PersonDto(
    Guid Id,
    string FullName,
    string? ExternalReference,
    DateTimeOffset CreatedAtUtc,
    int? EnrolledFaceCount,
    byte[]? Avatar = null,
    IReadOnlyList<FaceTemplateDto>? Faces = null);
