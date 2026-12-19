using MediatR;
using PersonIdentificationSystem.Application.Common.Exceptions;
using PersonIdentificationSystem.Contracts.Recognition;

namespace PersonIdentificationSystem.Application.Identification.Commands.IdentifyPerson;

public sealed class IdentifyPersonCommandHandler(
    IRecognitionService recognition,
    IdentificationWorkflow workflow) : IRequestHandler<IdentifyPersonCommand, IdentificationResultDto>
{
    public async Task<IdentificationResultDto> Handle(IdentifyPersonCommand request, CancellationToken cancellationToken)
    {
        var match = await recognition.IdentifyPhotoAsync(request.ImageStream, cancellationToken)
            ?? throw new FaceNotDetectedException();
        return await workflow.MatchAndLogAsync(match, cancellationToken);
    }
}
