using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PersonIdentificationSystem.Application.Access;
using PersonIdentificationSystem.Application.Access.Queries.ListZones;
using PersonIdentificationSystem.Application.Cameras;
using PersonIdentificationSystem.Application.Cameras.Commands.UpdateCamera;
using PersonIdentificationSystem.Application.Cameras.Queries.GetCameraById;
using PersonIdentificationSystem.Domain.Cameras;
using PersonIdentificationSystem.Domain.Exceptions;
using PersonIdentificationSystem.Domain.Users;
using PersonIdentificationSystem.Presentation.Auth;
using ValidationException = PersonIdentificationSystem.Application.Common.Exceptions.ValidationException;

namespace PersonIdentificationSystem.Presentation.Pages.Cameras;

public sealed class EditModel(ISender sender) : PageModel
{
    public CameraDto Camera { get; private set; } = null!;

    public IReadOnlyList<ZoneDto> Zones { get; private set; } = [];

    [BindProperty]
    public EditCameraInput Input { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken cancellationToken)
    {
        if (!User.IsInRole(nameof(UserRole.Administrator)))
        {
            return Forbid();
        }

        if (!await LoadAsync(id, cancellationToken))
        {
            return NotFound();
        }

        Input = new EditCameraInput
        {
            Name = Camera.Name,
            Location = Camera.Location,
            Kind = Camera.Kind,
            Monitored = Camera.Monitored,
            ZoneId = Camera.ZoneId,
            Direction = Camera.Direction,
            Latitude = CoordinateInput.Format(Camera.Latitude),
            Longitude = CoordinateInput.Format(Camera.Longitude),
        };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(Guid id, CancellationToken cancellationToken)
    {
        if (!User.IsInRole(nameof(UserRole.Administrator)))
        {
            return Forbid();
        }

        var validPosition = CoordinateInput.TryParse(Input.Latitude, out var latitude)
            & CoordinateInput.TryParse(Input.Longitude, out var longitude);
        if (!validPosition)
        {
            ModelState.AddModelError(string.Empty, "The position on the map is not valid. Pick it again.");
        }

        // A network camera gets its URL from the separate fields; the others have one address.
        var address = string.IsNullOrWhiteSpace(Input.Address) ? null : Input.Address;
        if (Input.Kind is CameraKind.Rtsp or CameraKind.HttpStream
            && !CameraSourceInput.TryBuildUrl(Input.Kind, Input.Host, Input.Port, Input.Path, Input.UserName, Input.Password, out address, out var sourceError))
        {
            ModelState.AddModelError(string.Empty, sourceError!);
        }

        if (ModelState.IsValid)
        {
            // No address keeps the source the camera has now.
            var newSource = address is not null;
            try
            {
                await sender.Send(
                    new UpdateCameraCommand(id, Input.Name, Input.Location, newSource ? Input.Kind : null, address, Input.Monitored, latitude, longitude, Input.ZoneId, Input.Direction),
                    cancellationToken);
                return RedirectToPage("/Cameras/Index");
            }
            catch (CameraNotFoundException)
            {
                return NotFound();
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

        return await LoadAsync(id, cancellationToken) ? Page() : NotFound();
    }

    public MapPickerModel MapPicker => MapPickerModel.For(
        "Input_Latitude",
        "Input_Longitude",
        CoordinateInput.TryParse(Input.Latitude, out var lat) ? lat : null,
        CoordinateInput.TryParse(Input.Longitude, out var lon) ? lon : null,
        []);

    private async Task<bool> LoadAsync(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            Camera = await sender.Send(new GetCameraByIdQuery(id), cancellationToken);
            if (User.IsAccessControl())
            {
                Zones = await sender.Send(new ListZonesQuery(), cancellationToken);
            }

            return true;
        }
        catch (CameraNotFoundException)
        {
            return false;
        }
    }

    public sealed class EditCameraInput
    {
        [Required(ErrorMessage = "A name is required."), StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [StringLength(200)]
        public string? Location { get; set; }

        public CameraKind Kind { get; set; }

        /// <summary>The device number of a webcam or the path of a video file.</summary>
        [StringLength(500)]
        public string? Address { get; set; }

        [StringLength(253)]
        public string? Host { get; set; }

        public string? Port { get; set; }

        [StringLength(200)]
        public string? Path { get; set; }

        [StringLength(100)]
        public string? UserName { get; set; }

        [StringLength(100)]
        public string? Password { get; set; }

        public bool Monitored { get; set; }

        /// <summary>Only in an access control organization.</summary>
        public Guid? ZoneId { get; set; }

        public CameraDirection? Direction { get; set; }

        /// <summary>Filled by the map. Text, so it is read with the invariant culture.</summary>
        public string? Latitude { get; set; }

        public string? Longitude { get; set; }
    }
}
