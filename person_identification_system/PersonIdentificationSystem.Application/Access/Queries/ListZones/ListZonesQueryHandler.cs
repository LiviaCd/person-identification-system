using MediatR;
using PersonIdentificationSystem.Domain.Access;

namespace PersonIdentificationSystem.Application.Access.Queries.ListZones;

public sealed class ListZonesQueryHandler(IZoneRepository zones) : IRequestHandler<ListZonesQuery, IReadOnlyList<ZoneDto>>
{
    public async Task<IReadOnlyList<ZoneDto>> Handle(ListZonesQuery request, CancellationToken cancellationToken) =>
        ZonePaths.From(await zones.GetAllAsync(cancellationToken));
}
