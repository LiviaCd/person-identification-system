using MediatR;
using PersonIdentificationSystem.Domain.Access;
using PersonIdentificationSystem.Domain.Common;
using PersonIdentificationSystem.Domain.Exceptions;

namespace PersonIdentificationSystem.Application.Access.Commands.RevokeAccess;

public sealed class RevokeAccessCommandHandler(IAccessGrantRepository grants, IUnitOfWork unitOfWork)
    : IRequestHandler<RevokeAccessCommand>
{
    public async Task Handle(RevokeAccessCommand request, CancellationToken cancellationToken)
    {
        var grant = await grants.GetByIdAsync(request.GrantId, cancellationToken);
        if (grant is null || grant.PersonId != request.PersonId)
        {
            throw new DomainException("That access does not exist.");
        }

        grants.Remove(grant);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
