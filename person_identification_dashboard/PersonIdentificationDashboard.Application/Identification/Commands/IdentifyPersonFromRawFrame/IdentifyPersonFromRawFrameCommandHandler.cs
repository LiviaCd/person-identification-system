using MediatR;
using PersonIdentificationDashboard.Application.Common.Interfaces;

namespace PersonIdentificationDashboard.Application.Identification.Commands.IdentifyPersonFromRawFrame;

public sealed class IdentifyPersonFromRawFrameCommandHandler(
    IFaceRecognitionService faceRecognitionService,
    IdentificationWorkflow workflow) : IRequestHandler<IdentifyPersonFromRawFrameCommand, IdentificationResultDto>
{
    public async Task<IdentificationResultDto> Handle(IdentifyPersonFromRawFrameCommand request, CancellationToken cancellationToken)
    {
        var extraction = await faceRecognitionService.ExtractEmbeddingFromRawFrameAsync(request.Frame, cancellationToken);
        return await workflow.MatchAndLogAsync(extraction, cancellationToken);
    }
}
