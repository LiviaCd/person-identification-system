using MediatR;
using PersonIdentificationSystem.Domain.Access;
using PersonIdentificationSystem.Domain.Common;
using PersonIdentificationSystem.Domain.Exceptions;

namespace PersonIdentificationSystem.Application.Access.Commands.CreateZone;

public sealed class CreateZoneCommandHandler(IZoneRepository zones, IUnitOfWork unitOfWork)
    : IRequestHandler<CreateZoneCommand, Guid>
{
    public async Task<Guid> Handle(CreateZoneCommand request, CancellationToken cancellationToken)
    {
        var parent = request.ParentZoneId is { } parentId
            ? await zones.GetByIdAsync(parentId, cancellationToken)
                ?? throw new DomainException("That zone does not exist.")
            : null;

        var zone = Zone.Create(request.Name, request.Kind, parent);
        if (await zones.NameExistsAsync(zone.Name, zone.ParentZoneId, cancellationToken))
        {
            throw new DomainException($"There is already a zone named \"{zone.Name}\" there.");
        }

        zones.Add(zone);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return zone.Id;
    }
}
