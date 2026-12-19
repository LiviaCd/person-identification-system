namespace PersonIdentificationDashboard.Contracts.Vision;

/// <summary>
/// Message: a camera saw a face worth a history row. <paramref name="PersonId"/> is null for a face
/// that matches nobody. <paramref name="Id"/> makes a second delivery recognizable.
/// </summary>
public sealed record SightingRecorded(Guid Id, Guid? PersonId, double Confidence, DateTimeOffset At, string Camera);
