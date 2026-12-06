namespace PersonIdentificationDashboard.Application.Persons;

public sealed record PersonDto(
    Guid Id,
    string FullName,
    string? ExternalReference,
    DateTimeOffset CreatedAtUtc,
    int EnrolledFaceCount);
