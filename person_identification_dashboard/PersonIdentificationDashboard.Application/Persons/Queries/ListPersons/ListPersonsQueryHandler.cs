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

        Dictionary<Guid, int>? faceCounts = null;
        try
        {
            var faces = await recognition.GetFacesAsync(persons.Select(p => p.Id).ToList(), cancellationToken);
            faceCounts = faces.GroupBy(f => f.PersonId).ToDictionary(g => g.Key, g => g.Count());
        }
        catch (RecognitionUnavailableException)
        {
            // The list is still useful without the face counts.
        }

        var items = persons
            .Select(p => new PersonDto(p.Id, p.FullName, p.ExternalReference, p.CreatedAtUtc, faceCounts?.GetValueOrDefault(p.Id), p.Avatar))
            .ToList();

        return new PagedResult<PersonDto>(items, totalCount, request.Page, request.PageSize);
    }
}
