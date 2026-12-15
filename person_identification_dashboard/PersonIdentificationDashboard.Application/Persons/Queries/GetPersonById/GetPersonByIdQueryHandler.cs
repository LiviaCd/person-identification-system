using MediatR;
using PersonIdentificationDashboard.Domain.Exceptions;
using PersonIdentificationDashboard.Domain.Persons;

namespace PersonIdentificationDashboard.Application.Persons.Queries.GetPersonById;

public sealed class GetPersonByIdQueryHandler(IPersonRepository personRepository)
    : IRequestHandler<GetPersonByIdQuery, PersonDto>
{
    public async Task<PersonDto> Handle(GetPersonByIdQuery request, CancellationToken cancellationToken)
    {
        var person = await personRepository.GetByIdWithFaceTemplatesAsync(request.PersonId, cancellationToken)
            ?? throw new PersonNotFoundException(request.PersonId);

        return new PersonDto(
            person.Id,
            person.FullName,
            person.ExternalReference,
            person.CreatedAtUtc,
            person.FaceTemplates.Count,
            person.Avatar,
            person.FaceTemplates
                .OrderByDescending(f => f.CreatedAtUtc)
                // Before each face kept its own picture, the person's avatar was the picture of the newest face.
                .Select((f, index) => new FaceTemplateDto(f.Id, f.CreatedAtUtc, f.Thumbnail ?? (index == 0 ? person.Avatar : null)))
                .ToList());
    }
}
