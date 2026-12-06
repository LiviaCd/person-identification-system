using MediatR;
using PersonIdentificationDashboard.Application.Common.Interfaces;

namespace PersonIdentificationDashboard.Application.Identification.Commands.IdentifyPerson;

public sealed class IdentifyPersonCommandHandler(
    IFaceRecognitionService faceRecognitionService,
    IdentificationWorkflow workflow) : IRequestHandler<IdentifyPersonCommand, IdentificationResultDto>
{
    public async Task<IdentificationResultDto> Handle(IdentifyPersonCommand request, CancellationToken cancellationToken)
    {
        var extraction = await faceRecognitionService.ExtractEmbeddingAsync(request.ImageStream, cancellationToken);
        return await workflow.MatchAndLogAsync(extraction, cancellationToken);
    }
}
