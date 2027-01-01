using MediatR;

namespace PersonIdentificationSystem.Application.Access.Commands.RevokeAccess;

public sealed record RevokeAccessCommand(Guid PersonId, Guid GrantId) : IRequest;
