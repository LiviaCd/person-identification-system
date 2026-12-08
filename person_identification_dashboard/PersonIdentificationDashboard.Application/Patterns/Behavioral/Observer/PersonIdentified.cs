namespace PersonIdentificationDashboard.Application.Patterns.Behavioral.Observer;

public sealed record PersonIdentified(Guid PersonId, string FullName, double Confidence, DateTimeOffset At, string Source);
