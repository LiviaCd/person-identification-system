using MediatR;

namespace PersonIdentificationSystem.Application.Identification.Queries.GetPersonTrace;

/// <summary>Where a person was seen by the cameras between two moments, in time order.</summary>
public sealed record GetPersonTraceQuery(Guid PersonId, DateTimeOffset FromUtc, DateTimeOffset ToUtc, double MinimumConfidence = 0.8)
    : IRequest<PersonTraceDto>;
