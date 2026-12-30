using MediatR;
using PersonIdentificationSystem.Domain.Cameras;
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
    ICameraRepository cameras,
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

        var registered = await cameras.GetAllAsync(cancellationToken);
        var byId = registered.ToDictionary(c => c.Id);
        var byName = registered.ToDictionary(c => c.Name, StringComparer.OrdinalIgnoreCase);

        // The camera is found by id, which survives a rename; sightings from before ids were saved are found
        // by name. From here on a sighting carries the current name, so the same camera is always one name.
        var sightings = attempts.Select(a =>
        {
            var camera = a.CameraId is { } id && byId.TryGetValue(id, out var byIdMatch)
                ? byIdMatch
                : byName.GetValueOrDefault(a.Camera!);
            return new Sighting(request.PersonId, camera?.Name ?? a.Camera!, a.AttemptedAtUtc, a.Confidence ?? 0, camera?.Id ?? a.CameraId);
        }).ToList();

        var pipeline = new TracePipelineBuilder()
            .Use(new ConfidenceFilterHandler(request.MinimumConfidence))
            .Use(new DeduplicationHandler(DuplicateWindow))
            .Use(new ChronologicalOrderHandler())
            .Use(new PlausibilityHandler(travelTimes))
            .Use(new SessionSplitHandler(SessionGap))
            .Use(new TraceAssemblyHandler())
            .Build();

        var context = await pipeline.RunAsync(new TraceContext(request.PersonId, sightings), cancellationToken);

        var positions = registered
            .Where(c => c.Latitude is not null && c.Longitude is not null)
            .ToDictionary(c => c.Name, c => (c.Latitude, c.Longitude), StringComparer.OrdinalIgnoreCase);

        var sessions = (context.Result?.Sessions ?? [])
            .Select(session => new TraceSessionDto(
                session[0].At,
                session[^1].At,
                session.Select(s => positions.TryGetValue(s.Camera, out var position)
                    ? new TraceStopDto(s.Camera, s.At, s.Confidence, position.Latitude, position.Longitude)
                    : new TraceStopDto(s.Camera, s.At, s.Confidence)).ToList()))
            .ToList();

        var rejected = context.Rejected
            .OrderBy(r => r.Sighting.At)
            .Select(r => new RejectedStopDto(r.Sighting.Camera, r.Sighting.At, r.Reason))
            .ToList();

        return new PersonTraceDto(request.PersonId, sessions, rejected);
    }
}
