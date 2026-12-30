using MediatR;
using PersonIdentificationSystem.Domain.Cameras;

namespace PersonIdentificationSystem.Application.Cameras.Commands.UpdateCamera;

/// <summary>Leave <paramref name="Kind"/> and <paramref name="Address"/> empty to keep the source; give both to change it.</summary>
public sealed record UpdateCameraCommand(Guid CameraId, string Name, string? Location, CameraKind? Kind, string? Address) : IRequest;
