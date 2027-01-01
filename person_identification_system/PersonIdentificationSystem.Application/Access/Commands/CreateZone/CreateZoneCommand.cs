using MediatR;
using PersonIdentificationSystem.Domain.Access;

namespace PersonIdentificationSystem.Application.Access.Commands.CreateZone;

public sealed record CreateZoneCommand(string Name, ZoneKind Kind, Guid? ParentZoneId) : IRequest<Guid>;
