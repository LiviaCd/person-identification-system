namespace PersonIdentificationSystem.Contracts.Alerts;

/// <summary>Message: a person with these active cases was recognized.</summary>
public sealed record AlertSighting(PersonIdentified Person, IReadOnlyList<ActiveCase> Cases, Guid OrganizationId = default);
