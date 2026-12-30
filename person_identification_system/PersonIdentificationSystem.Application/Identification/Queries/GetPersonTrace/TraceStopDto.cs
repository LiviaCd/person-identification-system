namespace PersonIdentificationSystem.Application.Identification.Queries.GetPersonTrace;

public sealed record TraceStopDto(string Camera, DateTimeOffset AtUtc, double Confidence);
