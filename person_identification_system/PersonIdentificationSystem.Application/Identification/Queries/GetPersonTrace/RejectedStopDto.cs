namespace PersonIdentificationSystem.Application.Identification.Queries.GetPersonTrace;

/// <summary>A sighting left out of the trace and the reason why.</summary>
public sealed record RejectedStopDto(string Camera, DateTimeOffset AtUtc, string Reason);
