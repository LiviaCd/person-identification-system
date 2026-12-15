using MediatR;
using PersonIdentificationDashboard.Application.Common.Models;
using PersonIdentificationDashboard.Domain.Persons;

namespace PersonIdentificationDashboard.Application.Persons.Queries.ListPersons;

public sealed class ListPersonsQueryHandler(IPersonRepository personRepository)
    : IRequestHandler<ListPersonsQuery, PagedResult<PersonDto>>
{
    public async Task<PagedResult<PersonDto>> Handle(ListPersonsQuery request, CancellationToken cancellationToken)
    {
        var skip = (request.Page - 1) * request.PageSize;

        var persons = await personRepository.GetPageAsync(skip, request.PageSize, cancellationToken);
        var totalCount = await personRepository.CountAsync(cancellationToken);

        var items = persons
            .Select(p => new PersonDto(p.Id, p.FullName, p.ExternalReference, p.CreatedAtUtc, p.FaceTemplates.Count, p.Avatar))
            .ToList();

        return new PagedResult<PersonDto>(items, totalCount, request.Page, request.PageSize);
    }
}
