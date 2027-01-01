using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PersonIdentificationSystem.Application.Access;
using PersonIdentificationSystem.Application.Access.Queries.ListZones;
using PersonIdentificationSystem.Application.Cameras;
using PersonIdentificationSystem.Application.Cameras.Commands.CheckCamera;
using PersonIdentificationSystem.Application.Cameras.Commands.RemoveCamera;
using PersonIdentificationSystem.Application.Cameras.Queries.ListCameras;
using PersonIdentificationSystem.Domain.Cameras;
using PersonIdentificationSystem.Domain.Exceptions;
using PersonIdentificationSystem.Domain.Users;
using PersonIdentificationSystem.Presentation.Auth;

namespace PersonIdentificationSystem.Presentation.Pages.Cameras;

public sealed class IndexModel(ISender sender) : PageModel
{
    public IReadOnlyList<ZoneDto> Zones { get; private set; } = [];

    public IReadOnlyList<CameraDto> Cameras { get; private set; } = [];

    /// <summary>Only administrators change cameras. Police may look at them.</summary>
    public bool CanChange => User.IsInRole(nameof(UserRole.Administrator));

    [TempData]
    public string? SuccessMessage { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task OnGetAsync(CancellationToken cancellationToken) => await LoadAsync(cancellationToken);

    public async Task<IActionResult> OnPostCheckAsync(Guid id, CancellationToken cancellationToken)
    {
        if (!CanChange)
        {
            return Forbid();
        }

        try
        {
            var camera = await sender.Send(new CheckCameraCommand(id), cancellationToken);
            if (camera.Status == CameraStatus.Online)
            {
                SuccessMessage = $"\"{camera.Name}\" can be reached.";
            }
            else
            {
                ErrorMessage = $"\"{camera.Name}\" could not be reached: {camera.LastError}";
            }
        }
        catch (CameraNotFoundException)
        {
            return NotFound();
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        if (!CanChange)
        {
            return Forbid();
        }

        try
        {
            await sender.Send(new RemoveCameraCommand(id), cancellationToken);
            SuccessMessage = "Camera removed.";
        }
        catch (CameraNotFoundException)
        {
            return NotFound();
        }

        return RedirectToPage();
    }

    /// <summary>The cameras that have a position, as the overview map reads them (JSON).</summary>
    public string OverviewJson => System.Text.Json.JsonSerializer.Serialize(
        Cameras
            .Where(c => c.Latitude is not null && c.Longitude is not null)
            .Select(c => new
            {
                id = c.Id,
                name = c.Name,
                status = c.Status.ToString(),
                monitored = c.Monitored,
                latitude = c.Latitude,
                longitude = c.Longitude,
                editUrl = CanChange ? Url.Page("/Cameras/Edit", new { id = c.Id }) : null,
            }));

    /// <summary>Where the map opens when there are no pins to fit.</summary>
    public MapPickerModel MapPicker => MapPickerModel.For("", "", null, null, Cameras.Select(c => (c.Latitude, c.Longitude)));

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        Cameras = await sender.Send(new ListCamerasQuery(), cancellationToken);
        if (User.IsAccessControl())
        {
            Zones = await sender.Send(new ListZonesQuery(), cancellationToken);
        }
    }
}
