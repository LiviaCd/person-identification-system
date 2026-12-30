using MediatR;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PersonIdentificationSystem.Application.Cameras;
using PersonIdentificationSystem.Application.Cameras.Queries.ListCameras;
using PersonIdentificationSystem.Domain.Faces;

namespace PersonIdentificationSystem.Presentation.Pages.Live;

public sealed class IndexModel(ISender sender) : PageModel
{
    /// <summary>Cameras an administrator registered; a session can start from one of them.</summary>
    public IReadOnlyList<CameraDto> Cameras { get; private set; } = [];

    /// <summary>Confidence at which a face counts as a match; the page marks it on every confidence bar.</summary>
    public double MatchThreshold => FaceMatcher.DefaultMatchThreshold;

    public async Task OnGetAsync(CancellationToken cancellationToken) =>
        Cameras = await sender.Send(new ListCamerasQuery(), cancellationToken);
}
