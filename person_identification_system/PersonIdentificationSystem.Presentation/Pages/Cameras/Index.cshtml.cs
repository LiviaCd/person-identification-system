using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PersonIdentificationSystem.Application.Cameras;
using PersonIdentificationSystem.Application.Cameras.Commands.CheckCamera;
using PersonIdentificationSystem.Application.Cameras.Commands.RegisterCamera;
using PersonIdentificationSystem.Application.Cameras.Commands.RemoveCamera;
using PersonIdentificationSystem.Application.Cameras.Queries.ListCameras;
using PersonIdentificationSystem.Domain.Cameras;
using PersonIdentificationSystem.Domain.Exceptions;
using PersonIdentificationSystem.Domain.Users;
using ValidationException = PersonIdentificationSystem.Application.Common.Exceptions.ValidationException;

namespace PersonIdentificationSystem.Presentation.Pages.Cameras;

public sealed class IndexModel(ISender sender) : PageModel
{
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

        if (ModelState.IsValid)
        {
            try
            {
                await sender.Send(
                    new RegisterCameraCommand(NewCamera.Name, NewCamera.Kind, NewCamera.Address, NewCamera.Location),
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

    private async Task LoadAsync(CancellationToken cancellationToken) =>
        Cameras = await sender.Send(new ListCamerasQuery(), cancellationToken);

    public sealed class NewCameraInput
    {
        [Required(ErrorMessage = "A name is required."), StringLength(100)]
        public string Name { get; set; } = string.Empty;

        public CameraKind Kind { get; set; } = CameraKind.Webcam;

        [Required(ErrorMessage = "An address is required."), StringLength(500)]
        public string Address { get; set; } = string.Empty;

        [StringLength(200)]
        public string? Location { get; set; }
    }
}
