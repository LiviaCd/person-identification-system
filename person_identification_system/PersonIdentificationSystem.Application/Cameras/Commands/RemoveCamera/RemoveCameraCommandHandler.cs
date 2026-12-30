using MediatR;
using PersonIdentificationSystem.Application.Patterns.Behavioral.Observer;
using PersonIdentificationSystem.Domain.Cameras;
using PersonIdentificationSystem.Domain.Common;
using PersonIdentificationSystem.Domain.Exceptions;

namespace PersonIdentificationSystem.Application.Cameras.Commands.RemoveCamera;

public sealed class RemoveCameraCommandHandler(
    ICameraRepository cameras,
    IUnitOfWork unitOfWork,
    ICameraEventPublisher events) : IRequestHandler<RemoveCameraCommand>
{
    public async Task Handle(RemoveCameraCommand request, CancellationToken cancellationToken)
    {
        var camera = await cameras.GetByIdAsync(request.CameraId, cancellationToken)
            ?? throw new CameraNotFoundException(request.CameraId);

        cameras.Remove(camera);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await events.NotifyAsync(
            new CameraChange(CameraChangeKind.Removed, camera.Id, camera.Name, camera.Kind, camera.Status),
            cancellationToken);
    }
}
