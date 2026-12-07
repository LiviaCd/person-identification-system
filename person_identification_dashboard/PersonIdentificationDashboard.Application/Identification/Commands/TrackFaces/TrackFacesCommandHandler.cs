using MediatR;
using PersonIdentificationDashboard.Application.Common.Interfaces;

namespace PersonIdentificationDashboard.Application.Identification.Commands.TrackFaces;

public sealed class TrackFacesCommandHandler(IFaceRecognitionService faceRecognitionService)
    : IRequestHandler<TrackFacesCommand>
{
    public async Task Handle(TrackFacesCommand request, CancellationToken cancellationToken) =>
        request.Tracker.Update(
            await faceRecognitionService.DetectFacesAsync(request.Frame, cancellationToken),
            request.CapturedAtUtc);
}
