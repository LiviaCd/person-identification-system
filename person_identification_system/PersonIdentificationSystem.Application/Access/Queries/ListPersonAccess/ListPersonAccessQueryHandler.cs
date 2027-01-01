using MediatR;
using PersonIdentificationSystem.Domain.Access;

namespace PersonIdentificationSystem.Application.Access.Queries.ListPersonAccess;

public sealed class ListPersonAccessQueryHandler(IAccessGrantRepository grants, IZoneRepository zones)
    : IRequestHandler<ListPersonAccessQuery, IReadOnlyList<AccessGrantDto>>
{
    public async Task<IReadOnlyList<AccessGrantDto>> Handle(ListPersonAccessQuery request, CancellationToken cancellationToken)
    {
        var paths = ZonePaths.From(await zones.GetAllAsync(cancellationToken)).ToDictionary(z => z.Id, z => z.Path);
        var own = await grants.GetByPersonAsync(request.PersonId, cancellationToken);

        return own
            .Select(g => new AccessGrantDto(
                g.Id, g.ZoneId, paths.GetValueOrDefault(g.ZoneId, "?"), g.Days,
                g.FromTime, g.ToTime, g.ValidFrom, g.ValidUntil))
            .OrderBy(g => g.Zone, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
