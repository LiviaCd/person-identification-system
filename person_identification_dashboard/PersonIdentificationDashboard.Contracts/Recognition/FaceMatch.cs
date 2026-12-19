namespace PersonIdentificationDashboard.Contracts.Recognition;

/// <summary><paramref name="PersonId"/> is null when nobody enrolled is similar enough.</summary>
public sealed record FaceMatch(Guid? PersonId, double Confidence);
