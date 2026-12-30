using MediatR;

namespace PersonIdentificationSystem.Application.Cameras.Queries.ListCameras;

public sealed record ListCamerasQuery : IRequest<IReadOnlyList<CameraDto>>;
