using MediatR;
using PersonIdentificationSystem.Application.Common.Exceptions;
using PersonIdentificationSystem.Contracts.Recognition;
using PersonIdentificationSystem.Domain.Common;
using PersonIdentificationSystem.Domain.Exceptions;
using PersonIdentificationSystem.Domain.Persons;

namespace PersonIdentificationSystem.Application.Faces.Commands.EnrollFace;

public sealed class EnrollFaceCommandHandler(
    IPersonRepository personRepository,
    IRecognitionService recognition,
    IUnitOfWork unitOfWork) : IRequestHandler<EnrollFaceCommand, Guid>
{
    public async Task<Guid> Handle(EnrollFaceCommand request, CancellationToken cancellationToken)
    {
        var person = await personRepository.GetByIdAsync(request.PersonId, cancellationToken)
            ?? throw new PersonNotFoundException(request.PersonId);

        var face = await recognition.EnrollAsync(person.Id, request.ImageStream, cancellationToken)
            ?? throw new FaceNotDetectedException();

        person.SetAvatar(face.Thumbnail);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        // A person has one photo. The old ones go only now, so a bad upload leaves the previous photo in place.
        var faces = await recognition.GetFacesAsync([person.Id], cancellationToken);
        foreach (var old in faces.Where(f => f.TemplateId != face.TemplateId))
        {
            await recognition.RemoveFaceAsync(person.Id, old.TemplateId, cancellationToken);
        }

        return face.TemplateId;
    }
}
