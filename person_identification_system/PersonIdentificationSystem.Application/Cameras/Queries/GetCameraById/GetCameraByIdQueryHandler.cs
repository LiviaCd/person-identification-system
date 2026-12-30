using MediatR;
using PersonIdentificationSystem.Domain.Cameras;
using PersonIdentificationSystem.Domain.Exceptions;

namespace PersonIdentificationSystem.Application.Cameras.Queries.GetCameraById;

public sealed class GetCameraByIdQueryHandler(ICameraRepository cameras) : IRequestHandler<GetCameraByIdQuery, CameraDto>
{
    public async Task<CameraDto> Handle(GetCameraByIdQuery request, CancellationToken cancellationToken) =>
        CameraDto.From(
            await cameras.GetByIdAsync(request.CameraId, cancellationToken)
            ?? throw new CameraNotFoundException(request.CameraId));
}
