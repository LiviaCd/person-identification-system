using MediatR;

namespace PersonIdentificationSystem.Application.Access.Queries.ListZones;

public sealed record ListZonesQuery : IRequest<IReadOnlyList<ZoneDto>>;
