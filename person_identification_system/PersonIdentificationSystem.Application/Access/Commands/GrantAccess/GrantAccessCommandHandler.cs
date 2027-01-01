using MediatR;
using PersonIdentificationSystem.Domain.Access;
using PersonIdentificationSystem.Domain.Common;
using PersonIdentificationSystem.Domain.Exceptions;
using PersonIdentificationSystem.Domain.Persons;

namespace PersonIdentificationSystem.Application.Access.Commands.GrantAccess;

public sealed class GrantAccessCommandHandler(
    IPersonRepository persons,
    IZoneRepository zones,
    IAccessGrantRepository grants,
    IUnitOfWork unitOfWork) : IRequestHandler<GrantAccessCommand, Guid>
{
    public async Task<Guid> Handle(GrantAccessCommand request, CancellationToken cancellationToken)
    {
        // Both lookups see only the current organization.
        _ = await persons.GetByIdAsync(request.PersonId, cancellationToken)
            ?? throw new PersonNotFoundException(request.PersonId);
        _ = await zones.GetByIdAsync(request.ZoneId, cancellationToken)
            ?? throw new DomainException("That zone does not exist.");

        var grant = AccessGrant.Create(
            request.PersonId, request.ZoneId, request.Days,
            request.FromTime, request.ToTime, request.ValidFrom, request.ValidUntil);

        grants.Add(grant);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return grant.Id;
    }
}
