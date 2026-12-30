using MediatR;
using PersonIdentificationSystem.Domain.Exceptions;
using PersonIdentificationSystem.Domain.Identification;
using PersonIdentificationSystem.Domain.Patterns.Behavioral.ChainOfResponsibility;
using PersonIdentificationSystem.Domain.Patterns.Behavioral.ChainOfResponsibility.Handlers;
using PersonIdentificationSystem.Domain.Persons;
using PersonIdentificationSystem.Domain.Tracing;

namespace PersonIdentificationSystem.Application.Identification.Queries.GetPersonTrace;

public sealed class GetPersonTraceQueryHandler(
    IPersonRepository personRepository,
    IIdentificationAttemptRepository attemptRepository,
    ICameraTravelTimes travelTimes)
    : IRequestHandler<GetPersonTraceQuery, PersonTraceDto>
{
    public static readonly TimeSpan DuplicateWindow = TimeSpan.FromSeconds(10);
    public static readonly TimeSpan SessionGap = TimeSpan.FromMinutes(15);

    public async Task<PersonTraceDto> Handle(GetPersonTraceQuery request, CancellationToken cancellationToken)
    {
        if (await personRepository.GetByIdAsync(request.PersonId, cancellationToken) is null)
        {
            throw new PersonNotFoundException(request.PersonId);
        }

        var attempts = await attemptRepository.GetCameraMatchesAsync(
            request.PersonId, request.FromUtc, request.ToUtc, cancellationToken);

        var sightings = attempts.Select(a => new Sighting(
            request.PersonId, a.Camera!, a.AttemptedAtUtc, a.Confidence ?? 0));

        var pipeline = new TracePipelineBuilder()
            .Use(new ConfidenceFilterHandler(request.MinimumConfidence))
            .Use(new DeduplicationHandler(DuplicateWindow))
            .Use(new ChronologicalOrderHandler())
            .Use(new PlausibilityHandler(travelTimes))
            .Use(new SessionSplitHandler(SessionGap))
            .Use(new TraceAssemblyHandler())
            .Build();

        var context = await pipeline.RunAsync(new TraceContext(request.PersonId, sightings), cancellationToken);

        var sessions = (context.Result?.Sessions ?? [])
            .Select(session => new TraceSessionDto(
                session[0].At,
                session[^1].At,
                session.Select(s => new TraceStopDto(s.Camera, s.At, s.Confidence)).ToList()))
            .ToList();

        var rejected = context.Rejected
            .OrderBy(r => r.Sighting.At)
            .Select(r => new RejectedStopDto(r.Sighting.Camera, r.Sighting.At, r.Reason))
            .ToList();

        return new PersonTraceDto(request.PersonId, sessions, rejected);
    }
}
