using MediatR;

namespace PersonIdentificationSystem.Application.Cameras.Commands.RemoveCamera;

public sealed record RemoveCameraCommand(Guid CameraId) : IRequest;
