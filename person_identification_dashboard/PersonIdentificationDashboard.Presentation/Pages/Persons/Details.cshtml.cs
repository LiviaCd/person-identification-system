using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PersonIdentificationDashboard.Application.Cases;
using PersonIdentificationDashboard.Application.Common.Exceptions;
using PersonIdentificationDashboard.Contracts.Recognition;
using PersonIdentificationDashboard.Application.Faces.Commands.EnrollFace;
using PersonIdentificationDashboard.Application.Persons;
using PersonIdentificationDashboard.Application.Persons.Commands.DeletePerson;
using PersonIdentificationDashboard.Application.Persons.Queries.GetPersonById;
using PersonIdentificationDashboard.Domain.Cases;
using PersonIdentificationDashboard.Domain.Exceptions;
using PersonIdentificationDashboard.Domain.Users;

namespace PersonIdentificationDashboard.Presentation.Pages.Persons;

public sealed class DetailsModel(ISender sender, IUserRepository users) : PageModel
{
    public PersonDto Person { get; private set; } = null!;

    public IReadOnlyList<CaseFile> Cases { get; private set; } = [];

    [BindProperty]
    public NewCaseInput NewCase { get; set; } = new();

    [TempData]
    public string? SuccessMessage { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken cancellationToken) =>
        await LoadAsync(id, cancellationToken) ? Page() : NotFound();

    public async Task<IActionResult> OnPostEnrollAsync(Guid id, IFormFile? photo, CancellationToken cancellationToken)
    {
        if (photo is null || photo.Length == 0)
        {
            ErrorMessage = "Choose a photo to enroll.";
            return RedirectToPage(new { id });
        }

        try
        {
            await using var stream = photo.OpenReadStream();
            await sender.Send(new EnrollFaceCommand(id, stream), cancellationToken);
            SuccessMessage = "Face enrolled.";
        }
        catch (PersonNotFoundException)
        {
            return NotFound();
        }
        catch (RecognitionUnavailableException)
        {
            ErrorMessage = "The recognition service is not answering. Try again in a moment.";
        }
        catch (FaceNotDetectedException)
        {
            ErrorMessage = "No face could be detected in that photo. Try a clearer, front-facing shot.";
        }

        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostOpenCaseAsync(Guid id, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            // The institution comes from the account, not from the form.
            var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var user = await users.GetByIdAsync(userId, cancellationToken);

            try
            {
                await sender.Send(
                    new OpenCaseCommand(
                        id,
                        NewCase.Type,
                        user!.Institution,
                        NewCase.ReferenceNumber,
                        NewCase.Description,
                        NewCase.LastSeenLocation,
                        ToUtc(NewCase.LastSeenAt),
                        ToUtc(NewCase.ValidUntil)),
                    cancellationToken);

                SuccessMessage = "Case opened.";
                return RedirectToPage(null, null, new { id }, "cases");
            }
            catch (PersonNotFoundException)
            {
                return NotFound();
            }
            catch (DomainException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
            }
        }

        return await LoadAsync(id, cancellationToken) ? Page() : NotFound();
    }

    public async Task<IActionResult> OnPostDeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeletePersonCommand(id), cancellationToken);
        return RedirectToPage("/Persons/Index");
    }

    // The browser sends a time without a zone: it is read as the server's local time.
    private static DateTimeOffset? ToUtc(DateTime? local) =>
        local is { } value ? new DateTimeOffset(value).ToUniversalTime() : null;

    private async Task<bool> LoadAsync(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            Person = await sender.Send(new GetPersonByIdQuery(id), cancellationToken);
        }
        catch (PersonNotFoundException)
        {
            return false;
        }

        Cases = await sender.Send(new GetPersonCasesQuery(id), cancellationToken);
        return true;
    }

    public sealed class NewCaseInput
    {
        public CaseType Type { get; set; } = CaseType.Missing;

        [StringLength(100), Display(Name = "Reference number (required for wanted)")]
        public string? ReferenceNumber { get; set; }

        [StringLength(2000)]
        public string? Description { get; set; }

        [StringLength(300), Display(Name = "Last seen at (required for missing)")]
        public string? LastSeenLocation { get; set; }

        [Display(Name = "Last seen on (required for missing)")]
        public DateTime? LastSeenAt { get; set; }

        [Display(Name = "Valid until (optional)")]
        public DateTime? ValidUntil { get; set; }
    }
}
