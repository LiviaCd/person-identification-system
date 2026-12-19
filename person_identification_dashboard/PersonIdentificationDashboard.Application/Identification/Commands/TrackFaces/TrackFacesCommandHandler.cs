using MediatR;
using PersonIdentificationDashboard.Contracts.Vision;

namespace PersonIdentificationDashboard.Application.Identification.Commands.TrackFaces;

public sealed class TrackFacesCommandHandler(IFaceLocator locator)
    : IRequestHandler<TrackFacesCommand>
{
    public async Task Handle(TrackFacesCommand request, CancellationToken cancellationToken) =>
        request.Tracker.Update(
            await locator.DetectFacesAsync(request.Frame, cancellationToken),
            request.CapturedAtUtc);
}
