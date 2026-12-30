using MediatR;
using PersonIdentificationSystem.Domain.Cameras;

namespace PersonIdentificationSystem.Application.Cameras.Commands.RegisterCamera;

public sealed record RegisterCameraCommand(string Name, CameraKind Kind, string Address, string? Location) : IRequest<Guid>;
