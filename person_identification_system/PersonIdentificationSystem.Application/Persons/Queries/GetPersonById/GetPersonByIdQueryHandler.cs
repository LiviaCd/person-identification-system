using MediatR;
using PersonIdentificationSystem.Contracts.Recognition;
using PersonIdentificationSystem.Domain.Exceptions;
using PersonIdentificationSystem.Domain.Persons;

namespace PersonIdentificationSystem.Application.Persons.Queries.GetPersonById;

public sealed class GetPersonByIdQueryHandler(IPersonRepository personRepository, IRecognitionService recognition)
    : IRequestHandler<GetPersonByIdQuery, PersonDto>
{
    public async Task<PersonDto> Handle(GetPersonByIdQuery request, CancellationToken cancellationToken)
    {
        var person = await personRepository.GetByIdAsync(request.PersonId, cancellationToken)
            ?? throw new PersonNotFoundException(request.PersonId);

        IReadOnlyList<EnrolledFace>? faces = null;
        try
        {
            faces = await recognition.GetFacesAsync([person.Id], cancellationToken);
        }
        catch (RecognitionUnavailableException)
        {
            // The person is still shown; only their faces are unknown.
        }

        return new PersonDto(
            person.Id,
            person.FullName,
            person.ExternalReference,
            person.CreatedAtUtc,
            faces?.Count,
            person.Avatar,
            (faces ?? [])
                .OrderByDescending(f => f.EnrolledAtUtc)
                // Before each face kept its own picture, the person's avatar was the picture of the newest face.
                .Select((f, index) => new FaceTemplateDto(f.TemplateId, f.EnrolledAtUtc, f.Thumbnail ?? (index == 0 ? person.Avatar : null)))
                .ToList(),
            person.DateOfBirth,
            person.Gender);
    }
}
