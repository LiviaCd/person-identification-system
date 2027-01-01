using MediatR;
using PersonIdentificationSystem.Application.Common.Interfaces;
using PersonIdentificationSystem.Application.Common.Models;
using PersonIdentificationSystem.Domain.Access;
using PersonIdentificationSystem.Domain.Organizations;
using PersonIdentificationSystem.Domain.Persons;

namespace PersonIdentificationSystem.Application.Access.Queries.ListAccessEvents;

public sealed class ListAccessEventsQueryHandler(
    IAccessEventRepository events,
    IPersonRepository persons,
    IOrganizationRepository organizations,
    ICurrentOrganization organization) : IRequestHandler<ListAccessEventsQuery, PagedResult<AccessEventDto>>
{
    public async Task<PagedResult<AccessEventDto>> Handle(ListAccessEventsQuery request, CancellationToken cancellationToken)
    {
        var page = Math.Max(request.Page, 1);
        var size = Math.Clamp(request.PageSize, 1, 100);
        var current = organization.Id is { } id ? await organizations.GetByIdAsync(id, cancellationToken) : null;

        var items = await events.GetPageAsync((page - 1) * size, size, cancellationToken);
        var pictured = await events.WithImageAsync(items.Select(e => e.Id).ToList(), cancellationToken);

        var names = new Dictionary<Guid, string>();
        foreach (var personId in items.Where(e => e.PersonId is not null).Select(e => e.PersonId!.Value).Distinct())
        {
            names[personId] = (await persons.GetByIdAsync(personId, cancellationToken))?.FullName ?? "Deleted person";
        }

        var rows = items
            .Select(e => new AccessEventDto(
                e.Id,
                current?.LocalTime(e.AtUtc) ?? e.AtUtc.UtcDateTime,
                e.Camera,
                e.Zone,
                e.Direction,
                e.PersonId,
                e.PersonId is { } personId ? names[personId] : null,
                e.Confidence,
                e.Decision,
                e.Reason,
                pictured.Contains(e.Id)))
            .ToList();

        return new PagedResult<AccessEventDto>(rows, await events.CountAsync(cancellationToken), page, size);
    }
}
