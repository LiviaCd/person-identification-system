using MediatR;

namespace PersonIdentificationSystem.Application.Cameras.Commands.CheckCamera;

/// <summary>Tries to reach the camera and records the result in its status.</summary>
public sealed record CheckCameraCommand(Guid CameraId) : IRequest<CameraDto>;
