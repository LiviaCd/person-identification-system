namespace PersonIdentificationSystem.Presentation.Endpoints;

public sealed record RegisterPersonRequest(string FullName, string? ExternalReference);
