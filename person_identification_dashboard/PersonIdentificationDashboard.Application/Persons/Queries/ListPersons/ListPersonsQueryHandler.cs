using MediatR;
using PersonIdentificationDashboard.Application.Common.Models;
using PersonIdentificationDashboard.Contracts.Recognition;
using PersonIdentificationDashboard.Domain.Persons;

namespace PersonIdentificationDashboard.Application.Persons.Queries.ListPersons;

public sealed class ListPersonsQueryHandler(IPersonRepository personRepository, IRecognitionService recognition)
    : IRequestHandler<ListPersonsQuery, PagedResult<PersonDto>>
{
    public async Task<PagedResult<PersonDto>> Handle(ListPersonsQuery request, CancellationToken cancellationToken)
    {
        var skip = (request.Page - 1) * request.PageSize;

        var persons = await personRepository.GetPageAsync(skip, request.PageSize, cancellationToken);
        var totalCount = await personRepository.CountAsync(cancellationToken);

        var faces = await recognition.GetFacesAsync(persons.Select(p => p.Id).ToList(), cancellationToken);
        var faceCounts = faces.GroupBy(f => f.PersonId).ToDictionary(g => g.Key, g => g.Count());

        var items = persons
            .Select(p => new PersonDto(p.Id, p.FullName, p.ExternalReference, p.CreatedAtUtc, faceCounts.GetValueOrDefault(p.Id), p.Avatar))
            .ToList();

        return new PagedResult<PersonDto>(items, totalCount, request.Page, request.PageSize);
    }
}
