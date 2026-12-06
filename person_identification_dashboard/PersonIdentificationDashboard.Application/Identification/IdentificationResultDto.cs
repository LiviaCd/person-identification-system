namespace PersonIdentificationDashboard.Application.Identification;

public sealed record IdentificationResultDto(
    bool IsMatch,
    Guid? PersonId,
    string? FullName,
    double Confidence);
