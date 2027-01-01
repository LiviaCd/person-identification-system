using MediatR;
using PersonIdentificationSystem.Domain.Access;

namespace PersonIdentificationSystem.Application.Access.Queries.GetAccessEventImage;

public sealed class GetAccessEventImageQueryHandler(IAccessEventRepository events)
    : IRequestHandler<GetAccessEventImageQuery, byte[]?>
{
    public Task<byte[]?> Handle(GetAccessEventImageQuery request, CancellationToken cancellationToken) =>
        events.GetImageAsync(request.EventId, cancellationToken);
}
