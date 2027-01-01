using MediatR;
using PersonIdentificationSystem.Application.Common.Interfaces;
using PersonIdentificationSystem.Application.Patterns.Behavioral.Observer;
using PersonIdentificationSystem.Domain.Cameras;
using PersonIdentificationSystem.Domain.Common;
using PersonIdentificationSystem.Domain.Patterns.Creational.Builder;

namespace PersonIdentificationSystem.Application.Cameras.Commands.RegisterCamera;

public sealed class RegisterCameraCommandHandler(
    ICameraRepository cameras,
    IUnitOfWork unitOfWork,
    IDateTimeProvider clock,
    ICameraEventPublisher events,
    CameraPlacement placement) : IRequestHandler<RegisterCameraCommand, Guid>
{
    public async Task<Guid> Handle(RegisterCameraCommand request, CancellationToken cancellationToken)
    {
        var mode = await placement.CheckAsync(request.ZoneId, cancellationToken);
        var camera = CameraBuilder.Named(request.Name)
            .From(request.Kind, request.Address)
            .At(request.Location)
            .Monitored(request.Monitored)
            .AtCoordinates(request.Latitude, request.Longitude)
            .For(mode)
            .InZone(request.ZoneId, request.Direction)
            .Build(clock.UtcNow);

        if (await cameras.NameExistsAsync(camera.Name, null, cancellationToken))
        {
            throw CameraNameTaken.Error(camera.Name);
        }

        cameras.Add(camera);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await events.NotifyAsync(
            new CameraChange(CameraChangeKind.Registered, camera.Id, camera.Name, camera.Kind, camera.Status),
            cancellationToken);

        return camera.Id;
    }
}
