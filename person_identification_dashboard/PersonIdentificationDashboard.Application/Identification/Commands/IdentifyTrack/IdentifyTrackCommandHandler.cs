using MediatR;
using Microsoft.Extensions.Logging;
using PersonIdentificationDashboard.Contracts.Recognition;

namespace PersonIdentificationDashboard.Application.Identification.Commands.IdentifyTrack;

public sealed class IdentifyTrackCommandHandler(
    IRecognitionService recognition,
    IdentificationWorkflow workflow,
    ILogger<IdentifyTrackCommandHandler> logger) : IRequestHandler<IdentifyTrackCommand>
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(1);

    public async Task Handle(IdentifyTrackCommand request, CancellationToken cancellationToken)
    {
        FaceMatch match;
        try
        {
            match = await recognition.IdentifyAsync(request.Frame, request.Request.Face, cancellationToken);
        }
        catch (RecognitionUnavailableException ex)
        {
            // The video and the tracking go on; the face stays unidentified and is asked about again.
            logger.LogWarning("Face not identified: {Error}", ex.Message);
            await Task.Delay(RetryDelay, cancellationToken);
            return;
        }

        cancellationToken.ThrowIfCancellationRequested();
        await workflow.IdentifyTrackAsync(match, request.Tracker, request.Request, request.Throttle, request.Camera, cancellationToken);
    }
}
