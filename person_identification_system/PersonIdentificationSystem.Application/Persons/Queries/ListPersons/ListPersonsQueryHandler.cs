using MediatR;
using PersonIdentificationSystem.Application.Common.Models;
using PersonIdentificationSystem.Contracts.Recognition;
using PersonIdentificationSystem.Domain.Persons;

namespace PersonIdentificationSystem.Application.Persons.Queries.ListPersons;

public sealed class ListPersonsQueryHandler(IPersonRepository personRepository, IRecognitionService recognition)
    : IRequestHandler<ListPersonsQuery, PagedResult<PersonDto>>
{
    public async Task<PagedResult<PersonDto>> Handle(ListPersonsQuery request, CancellationToken cancellationToken)
    {
        var skip = (request.Page - 1) * request.PageSize;

        var persons = await personRepository.GetPageAsync(skip, request.PageSize, request.Search, cancellationToken);
        var totalCount = await personRepository.CountAsync(request.Search, cancellationToken);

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
            .Select(p => new PersonDto(p.Id, p.FullName, p.ExternalReference, p.CreatedAtUtc, faceCounts?.GetValueOrDefault(p.Id), p.Avatar, DateOfBirth: p.DateOfBirth, Gender: p.Gender))
            .ToList();

        return new PagedResult<PersonDto>(items, totalCount, request.Page, request.PageSize);
    }
}
