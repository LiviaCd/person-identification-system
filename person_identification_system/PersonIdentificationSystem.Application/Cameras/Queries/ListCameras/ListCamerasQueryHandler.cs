using MediatR;
using PersonIdentificationSystem.Domain.Cameras;

namespace PersonIdentificationSystem.Application.Cameras.Queries.ListCameras;

public sealed class ListCamerasQueryHandler(ICameraRepository cameras)
    : IRequestHandler<ListCamerasQuery, IReadOnlyList<CameraDto>>
{
    public async Task<IReadOnlyList<CameraDto>> Handle(ListCamerasQuery request, CancellationToken cancellationToken) =>
        (await cameras.GetAllAsync(cancellationToken)).Select(CameraDto.From).ToList();
}
