using MediatR;
using Microsoft.AspNetCore.Mvc;
using PersonIdentificationSystem.Application.Cameras;
using PersonIdentificationSystem.Application.Cameras.Commands.UpdateCamera;
using PersonIdentificationSystem.Application.Cameras.Queries.GetCameraById;
using PersonIdentificationSystem.Domain.Cameras;
using PersonIdentificationSystem.Domain.Exceptions;
using PersonIdentificationSystem.Domain.Users;
using ValidationException = PersonIdentificationSystem.Application.Common.Exceptions.ValidationException;

namespace PersonIdentificationSystem.Presentation.Pages.Cameras;

public sealed class EditModel(ISender sender) : CameraFormModel(sender)
{
    public CameraDto Camera { get; private set; } = null!;

    public override bool IsNew => false;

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

        Input = new CameraInput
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

        var (address, latitude, longitude) = ReadInput();

        if (ModelState.IsValid)
        {
            // No address keeps the source the camera has now.
            var newSource = address is not null;
            try
            {
                await Sender.Send(
                    new UpdateCameraCommand(id, Input.Name, Input.Location, newSource ? Input.Kind : null, address, Input.Monitored, latitude, longitude, Input.ZoneId, Input.Direction),
                    cancellationToken);
                TempData["SuccessMessage"] = $"\"{Input.Name.Trim()}\" was saved.";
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

    private async Task<bool> LoadAsync(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            Camera = await Sender.Send(new GetCameraByIdQuery(id), cancellationToken);
            await LoadZonesAsync(cancellationToken);

            return true;
        }
        catch (CameraNotFoundException)
        {
            return false;
        }
    }
}
