using MediatR;
using PersonIdentificationDashboard.Application.Common.Interfaces;

namespace PersonIdentificationDashboard.Application.Identification.Commands.IdentifyTrack;

public sealed class IdentifyTrackCommandHandler(
    IFaceRecognitionService faceRecognitionService,
    IdentificationWorkflow workflow) : IRequestHandler<IdentifyTrackCommand>
{
    public async Task Handle(IdentifyTrackCommand request, CancellationToken cancellationToken)
    {
        var embedding = await faceRecognitionService.GenerateEmbeddingAsync(request.Frame, request.Request.Face, cancellationToken);

        // The embedding does not observe the token. If the session was stopped meanwhile, quit here:
        // opening a database connection with a cancelled token makes EF Core log an error.
        cancellationToken.ThrowIfCancellationRequested();

        await workflow.IdentifyTrackAsync(embedding, request.Tracker, request.Request, request.Throttle, cancellationToken);
    }
}
