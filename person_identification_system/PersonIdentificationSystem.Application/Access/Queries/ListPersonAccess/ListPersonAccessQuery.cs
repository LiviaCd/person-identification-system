using MediatR;

namespace PersonIdentificationSystem.Application.Access.Queries.ListPersonAccess;

public sealed record ListPersonAccessQuery(Guid PersonId) : IRequest<IReadOnlyList<AccessGrantDto>>;
