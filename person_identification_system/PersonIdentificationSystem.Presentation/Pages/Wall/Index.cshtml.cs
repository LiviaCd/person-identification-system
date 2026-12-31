using MediatR;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PersonIdentificationSystem.Application.Cameras;
using PersonIdentificationSystem.Application.Cameras.Queries.ListCameras;

namespace PersonIdentificationSystem.Presentation.Pages.Wall;

public sealed class IndexModel(ISender sender) : PageModel
{
    /// <summary>Every registered camera; the ones that are watched all the time come first.</summary>
    public IReadOnlyList<CameraDto> Cameras { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken) =>
        Cameras = (await sender.Send(new ListCamerasQuery(), cancellationToken))
            .OrderByDescending(c => c.Monitored)
            .ThenBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
}
