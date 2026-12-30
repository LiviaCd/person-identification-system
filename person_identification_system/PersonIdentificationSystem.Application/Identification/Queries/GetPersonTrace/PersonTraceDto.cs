namespace PersonIdentificationSystem.Application.Identification.Queries.GetPersonTrace;

public sealed record PersonTraceDto(
    Guid PersonId,
    IReadOnlyList<TraceSessionDto> Sessions,
    IReadOnlyList<RejectedStopDto> Rejected);
