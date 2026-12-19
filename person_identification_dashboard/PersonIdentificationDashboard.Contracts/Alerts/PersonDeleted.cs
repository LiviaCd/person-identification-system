namespace PersonIdentificationDashboard.Contracts.Alerts;

/// <summary>Message: forget everything about this person.</summary>
public sealed record PersonDeleted(Guid PersonId);
