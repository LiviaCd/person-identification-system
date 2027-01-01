using MediatR;
using PersonIdentificationSystem.Application.Common.Interfaces;
using PersonIdentificationSystem.Application.Patterns.Behavioral.Observer;
using PersonIdentificationSystem.Domain.Cameras;
using PersonIdentificationSystem.Domain.Common;
using PersonIdentificationSystem.Domain.Exceptions;

namespace PersonIdentificationSystem.Application.Cameras.Commands.UpdateCamera;

public sealed class UpdateCameraCommandHandler(
    ICameraRepository cameras,
    IUnitOfWork unitOfWork,
    IDateTimeProvider clock,
    ICameraEventPublisher events,
    CameraPlacement placement) : IRequestHandler<UpdateCameraCommand>
{
    public async Task Handle(UpdateCameraCommand request, CancellationToken cancellationToken)
    {
        var camera = await cameras.GetByIdAsync(request.CameraId, cancellationToken)
            ?? throw new CameraNotFoundException(request.CameraId);

        var mode = await placement.CheckAsync(request.ZoneId, cancellationToken);
        camera.Edit(request.Name, request.Location, request.Kind, string.IsNullOrWhiteSpace(request.Address) ? null : request.Address, clock.UtcNow, request.Monitored, request.Latitude, request.Longitude, mode, request.ZoneId, request.Direction);

        if (await cameras.NameExistsAsync(camera.Name, camera.Id, cancellationToken))
        {
            throw CameraNameTaken.Error(camera.Name);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await events.NotifyAsync(
            new CameraChange(CameraChangeKind.Updated, camera.Id, camera.Name, camera.Kind, camera.Status),
            cancellationToken);
    }
}
