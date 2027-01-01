using MediatR;
using PersonIdentificationSystem.Domain.Access;
using PersonIdentificationSystem.Domain.Common;
using PersonIdentificationSystem.Domain.Exceptions;

namespace PersonIdentificationSystem.Application.Access.Commands.DeleteZone;

public sealed class DeleteZoneCommandHandler(IZoneRepository zones, IUnitOfWork unitOfWork)
    : IRequestHandler<DeleteZoneCommand>
{
    public async Task Handle(DeleteZoneCommand request, CancellationToken cancellationToken)
    {
        var zone = await zones.GetByIdAsync(request.ZoneId, cancellationToken)
            ?? throw new DomainException("That zone does not exist.");

        if (await zones.IsUsedAsync(zone.Id, cancellationToken))
        {
            throw new DomainException("Remove or move the zones and cameras inside this zone first.");
        }

        zones.Remove(zone);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
