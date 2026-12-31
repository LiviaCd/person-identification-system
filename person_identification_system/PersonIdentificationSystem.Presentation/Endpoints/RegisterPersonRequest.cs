using PersonIdentificationSystem.Domain.Persons;

namespace PersonIdentificationSystem.Presentation.Endpoints;

public sealed record RegisterPersonRequest(string FullName, string? ExternalReference,
    DateOnly? DateOfBirth = null,
    Gender? Gender = null);
