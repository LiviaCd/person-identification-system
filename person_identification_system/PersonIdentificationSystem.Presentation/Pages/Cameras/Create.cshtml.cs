using MediatR;
using Microsoft.AspNetCore.Mvc;
using PersonIdentificationSystem.Application.Cameras;
using PersonIdentificationSystem.Application.Cameras.Commands.RegisterCamera;
using PersonIdentificationSystem.Application.Cameras.Queries.ListCameras;
using PersonIdentificationSystem.Domain.Cameras;
using PersonIdentificationSystem.Domain.Exceptions;
using PersonIdentificationSystem.Domain.Users;
using ValidationException = PersonIdentificationSystem.Application.Common.Exceptions.ValidationException;

namespace PersonIdentificationSystem.Presentation.Pages.Cameras;

public sealed class CreateModel(ISender sender) : CameraFormModel(sender)
{
    private IReadOnlyList<CameraDto> _others = [];

    public override bool IsNew => true;

    /// <summary>The map opens near the cameras there already are.</summary>
    public override MapPickerModel MapPicker => MapPickerFor(_others.Select(c => (c.Latitude, c.Longitude)));

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (!User.IsInRole(nameof(UserRole.Administrator)))
        {
            return Forbid();
        }

        await LoadAsync(cancellationToken);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!User.IsInRole(nameof(UserRole.Administrator)))
        {
            return Forbid();
        }

        var (address, latitude, longitude) = ReadInput();
        if (ModelState.IsValid)
        {
            try
            {
                await Sender.Send(
                    new RegisterCameraCommand(Input.Name, Input.Kind, address!, Input.Location, Input.Monitored, latitude, longitude, Input.ZoneId, Input.Direction),
                    cancellationToken);
                var next = Input.Kind is CameraKind.Rtsp or CameraKind.HttpStream ? " Check it to see if it can be reached." : "";
                TempData["SuccessMessage"] = $"\"{Input.Name.Trim()}\" was registered.{next}";
                return RedirectToPage("/Cameras/Index");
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

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        _others = await Sender.Send(new ListCamerasQuery(), cancellationToken);
        await LoadZonesAsync(cancellationToken);
    }
}
