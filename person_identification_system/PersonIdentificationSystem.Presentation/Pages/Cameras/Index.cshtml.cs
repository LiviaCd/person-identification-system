using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PersonIdentificationSystem.Application.Access;
using PersonIdentificationSystem.Application.Access.Queries.ListZones;
using PersonIdentificationSystem.Application.Cameras;
using PersonIdentificationSystem.Application.Cameras.Commands.CheckCamera;
using PersonIdentificationSystem.Application.Cameras.Commands.RegisterCamera;
using PersonIdentificationSystem.Application.Cameras.Commands.RemoveCamera;
using PersonIdentificationSystem.Application.Cameras.Queries.ListCameras;
using PersonIdentificationSystem.Domain.Cameras;
using PersonIdentificationSystem.Domain.Exceptions;
using PersonIdentificationSystem.Domain.Users;
using PersonIdentificationSystem.Presentation.Auth;
using ValidationException = PersonIdentificationSystem.Application.Common.Exceptions.ValidationException;

namespace PersonIdentificationSystem.Presentation.Pages.Cameras;

public sealed class IndexModel(ISender sender) : PageModel
{
    public IReadOnlyList<ZoneDto> Zones { get; private set; } = [];

    [BindProperty]
    public NewCameraInput NewCamera { get; set; } = new();

    public IReadOnlyList<CameraDto> Cameras { get; private set; } = [];

    /// <summary>Only administrators change cameras. Police may look at them.</summary>
    public bool CanChange => User.IsInRole(nameof(UserRole.Administrator));

    [TempData]
    public string? SuccessMessage { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task OnGetAsync(CancellationToken cancellationToken) => await LoadAsync(cancellationToken);

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!CanChange)
        {
            return Forbid();
        }

        var validPosition = CoordinateInput.TryParse(NewCamera.Latitude, out var latitude)
            & CoordinateInput.TryParse(NewCamera.Longitude, out var longitude);
        if (!validPosition)
        {
            ModelState.AddModelError(string.Empty, "The position on the map is not valid. Pick it again.");
        }

        if (ModelState.IsValid)
        {
            try
            {
                await sender.Send(
                    new RegisterCameraCommand(NewCamera.Name, NewCamera.Kind, NewCamera.Address, NewCamera.Location, NewCamera.Monitored, latitude, longitude, NewCamera.ZoneId, NewCamera.Direction),
                    cancellationToken);
                SuccessMessage = $"\"{NewCamera.Name.Trim()}\" was registered. Check it to see if it can be reached.";
                return RedirectToPage();
            }
            catch (DomainException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
            }
            catch (ValidationException ex)
            {
                foreach (var message in ex.Errors.SelectMany(e => e.Value))
                {
                    ModelState.AddModelError(string.Empty, message);
                }
            }
        }

        await LoadAsync(cancellationToken);
        return Page();
    }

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

    public MapPickerModel MapPicker => MapPickerModel.For(
        "NewCamera_Latitude",
        "NewCamera_Longitude",
        CoordinateInput.TryParse(NewCamera.Latitude, out var lat) ? lat : null,
        CoordinateInput.TryParse(NewCamera.Longitude, out var lon) ? lon : null,
        Cameras.Select(c => (c.Latitude, c.Longitude)));

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        Cameras = await sender.Send(new ListCamerasQuery(), cancellationToken);
        if (User.IsAccessControl())
        {
            Zones = await sender.Send(new ListZonesQuery(), cancellationToken);
        }
    }

    public sealed class NewCameraInput
    {
        [Required(ErrorMessage = "A name is required."), StringLength(100)]
        public string Name { get; set; } = string.Empty;

        public CameraKind Kind { get; set; } = CameraKind.Webcam;

        [Required(ErrorMessage = "An address is required."), StringLength(500)]
        public string Address { get; set; } = string.Empty;

        [StringLength(200)]
        public string? Location { get; set; }

        public bool Monitored { get; set; }

        /// <summary>Only in an access control organization.</summary>
        public Guid? ZoneId { get; set; }

        public CameraDirection? Direction { get; set; }

        /// <summary>Filled by the map. Text, so it is read with the invariant culture.</summary>
        public string? Latitude { get; set; }

        public string? Longitude { get; set; }
    }
}
