using MediatR;
using PersonIdentificationDashboard.Application.Common.Exceptions;
using PersonIdentificationDashboard.Application.Common.Interfaces;
using PersonIdentificationDashboard.Domain.Common;
using PersonIdentificationDashboard.Domain.Exceptions;
using PersonIdentificationDashboard.Domain.Faces;
using PersonIdentificationDashboard.Domain.Persons;

namespace PersonIdentificationDashboard.Application.Faces.Commands.EnrollFace;

public sealed class EnrollFaceCommandHandler(
    IPersonRepository personRepository,
    IFaceRecognitionService faceRecognitionService,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : IRequestHandler<EnrollFaceCommand, Guid>
{
    public async Task<Guid> Handle(EnrollFaceCommand request, CancellationToken cancellationToken)
    {
        var person = await personRepository.GetByIdWithFaceTemplatesAsync(request.PersonId, cancellationToken)
            ?? throw new PersonNotFoundException(request.PersonId);

        var extraction = await faceRecognitionService.ExtractEmbeddingAsync(request.ImageStream, cancellationToken);
        if (!extraction.FaceDetected)
        {
            throw new FaceNotDetectedException();
        }

        var embedding = FaceEmbedding.Create(extraction.Embedding!);
        var template = person.EnrollFace(embedding, dateTimeProvider.UtcNow, extraction.Thumbnail);

        personRepository.AddFaceTemplate(template);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return template.Id;
    }
}
