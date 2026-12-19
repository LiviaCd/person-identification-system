namespace PersonIdentificationDashboard.Contracts.Alerts;

public sealed record PersonIdentified(Guid PersonId, string FullName, double Confidence, DateTimeOffset At, string Source, string? Camera = null);
