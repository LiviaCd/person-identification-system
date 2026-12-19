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

        return face.TemplateId;
    }
}
