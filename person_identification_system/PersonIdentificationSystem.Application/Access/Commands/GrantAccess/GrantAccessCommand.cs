using MediatR;
using PersonIdentificationSystem.Domain.Access;

namespace PersonIdentificationSystem.Application.Access.Commands.GrantAccess;

public sealed record GrantAccessCommand(
    Guid PersonId,
    Guid ZoneId,
    AccessDays Days,
    TimeOnly? FromTime = null,
    TimeOnly? ToTime = null,
    DateOnly? ValidFrom = null,
    DateOnly? ValidUntil = null) : IRequest<Guid>;
