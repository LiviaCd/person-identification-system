using MediatR;

namespace PersonIdentificationSystem.Application.Access.Commands.DeleteZone;

/// <summary>Also removes the access given to the zone.</summary>
public sealed record DeleteZoneCommand(Guid ZoneId) : IRequest;
