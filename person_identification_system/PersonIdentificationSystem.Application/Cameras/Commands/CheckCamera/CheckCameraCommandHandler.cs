using MediatR;
using PersonIdentificationSystem.Application.Common.Interfaces;
using PersonIdentificationSystem.Application.Patterns.Behavioral.Observer;
using PersonIdentificationSystem.Domain.Cameras;
using PersonIdentificationSystem.Domain.Common;
using PersonIdentificationSystem.Domain.Exceptions;

namespace PersonIdentificationSystem.Application.Cameras.Commands.CheckCamera;

public sealed class CheckCameraCommandHandler(
    ICameraRepository cameras,
    IEnumerable<ICameraProbe> probes,
    IUnitOfWork unitOfWork,
    IDateTimeProvider clock,
    ICameraEventPublisher events) : IRequestHandler<CheckCameraCommand, CameraDto>
{
    public async Task<CameraDto> Handle(CheckCameraCommand request, CancellationToken cancellationToken)
    {
        var camera = await cameras.GetByIdAsync(request.CameraId, cancellationToken)
            ?? throw new CameraNotFoundException(request.CameraId);

        var probe = probes.FirstOrDefault(p => p.Kind == camera.Kind)
            ?? throw new DomainException($"A {camera.Kind} camera cannot be checked from the dashboard.");

        camera.BeginConnect(clock.UtcNow);
        var result = await probe.CheckAsync(camera.Address, cancellationToken);

        if (result.Reachable)
        {
            camera.MarkConnected(clock.UtcNow);
        }
        else
        {
            camera.MarkFailed(result.Message ?? "The camera could not be reached.", clock.UtcNow);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await events.NotifyAsync(
            new CameraChange(CameraChangeKind.StatusChanged, camera.Id, camera.Name, camera.Kind, camera.Status),
            cancellationToken);

        return CameraDto.From(camera);
    }
}
