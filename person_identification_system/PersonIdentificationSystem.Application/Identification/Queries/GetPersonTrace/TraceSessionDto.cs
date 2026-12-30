namespace PersonIdentificationSystem.Application.Identification.Queries.GetPersonTrace;

public sealed record TraceSessionDto(DateTimeOffset StartUtc, DateTimeOffset EndUtc, IReadOnlyList<TraceStopDto> Stops);
