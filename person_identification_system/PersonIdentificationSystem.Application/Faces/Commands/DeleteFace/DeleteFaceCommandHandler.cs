using MediatR;
using PersonIdentificationSystem.Contracts.Recognition;
using PersonIdentificationSystem.Domain.Common;
using PersonIdentificationSystem.Domain.Exceptions;
using PersonIdentificationSystem.Domain.Persons;

namespace PersonIdentificationSystem.Application.Faces.Commands.DeleteFace;

public sealed class DeleteFaceCommandHandler(
    IPersonRepository personRepository,
    IRecognitionService recognition,
    IUnitOfWork unitOfWork) : IRequestHandler<DeleteFaceCommand>
{
    public async Task Handle(DeleteFaceCommand request, CancellationToken cancellationToken)
    {
        var person = await personRepository.GetByIdAsync(request.PersonId, cancellationToken)
            ?? throw new PersonNotFoundException(request.PersonId);

        // All templates, so that an older one does not take the place of the deleted photo.
        await recognition.RemovePersonAsync(person.Id, cancellationToken);

        person.ReplaceAvatar(null);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
