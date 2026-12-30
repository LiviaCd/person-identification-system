using MediatR;

namespace PersonIdentificationSystem.Application.Cameras.Queries.GetCameraById;

public sealed record GetCameraByIdQuery(Guid CameraId) : IRequest<CameraDto>;
