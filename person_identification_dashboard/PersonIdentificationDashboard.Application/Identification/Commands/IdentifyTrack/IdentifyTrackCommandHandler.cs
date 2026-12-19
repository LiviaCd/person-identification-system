using MediatR;
using PersonIdentificationDashboard.Contracts.Recognition;

namespace PersonIdentificationDashboard.Application.Identification.Commands.IdentifyTrack;

public sealed class IdentifyTrackCommandHandler(
    IRecognitionService recognition,
    IdentificationWorkflow workflow) : IRequestHandler<IdentifyTrackCommand>
{
    public async Task Handle(IdentifyTrackCommand request, CancellationToken cancellationToken)
    {
        var match = await recognition.IdentifyAsync(request.Frame, request.Request.Face, cancellationToken);
        await workflow.IdentifyTrackAsync(match, request.Tracker, request.Request, request.Throttle, request.Camera, cancellationToken);
    }
}
