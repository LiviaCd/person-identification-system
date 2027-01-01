using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PersonIdentificationSystem.Application.Access;
using PersonIdentificationSystem.Application.Access.Commands.GrantAccess;
using PersonIdentificationSystem.Application.Access.Commands.RevokeAccess;
using PersonIdentificationSystem.Application.Access.Queries.ListPersonAccess;
using PersonIdentificationSystem.Application.Access.Queries.ListZones;
using PersonIdentificationSystem.Application.Cases;
using PersonIdentificationSystem.Application.Common.Exceptions;
using PersonIdentificationSystem.Contracts.Recognition;
using PersonIdentificationSystem.Application.Faces.Commands.DeleteFace;
using PersonIdentificationSystem.Application.Faces.Commands.EnrollFace;
using PersonIdentificationSystem.Application.Identification.Queries.GetPersonTrace;
using PersonIdentificationSystem.Application.Persons;
using PersonIdentificationSystem.Application.Persons.Commands.DeletePerson;
using PersonIdentificationSystem.Application.Persons.Queries.GetPersonById;
using PersonIdentificationSystem.Domain.Access;
using PersonIdentificationSystem.Domain.Cases;
using PersonIdentificationSystem.Domain.Exceptions;
using PersonIdentificationSystem.Domain.Users;
using PersonIdentificationSystem.Presentation.Auth;

namespace PersonIdentificationSystem.Presentation.Pages.Persons;

public class DetailsModel(ISender sender, IUserRepository users) : PageModel
{
    public const int SightingDays = 30;

    private const int SightingsShown = 10;

    protected ISender Sender => sender;

    /// <summary>The search and the page of the list the person was opened from, to go back there.</summary>
    [BindProperty(SupportsGet = true, Name = "q")]
    public string? Search { get; set; }

    [BindProperty(SupportsGet = true, Name = "p")]
    public int? PageNumber { get; set; }

    /// <summary>The newest places the cameras saw this person, the latest first.</summary>
    public IReadOnlyList<TraceStopDto> Sightings { get; private set; } = [];

    public PersonDto Person { get; private set; } = null!;

    public IReadOnlyList<CaseFile> Cases { get; private set; } = [];

    [BindProperty]
    public NewCaseInput NewCase { get; set; } = new();

    /// <summary>Filled only in an access control organization, like <see cref="Zones"/>.</summary>
    public IReadOnlyList<AccessGrantDto> Access { get; private set; } = [];

    public IReadOnlyList<ZoneDto> Zones { get; private set; } = [];

    [BindProperty]
    public NewGrantInput NewGrant { get; set; } = new();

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
            ErrorMessage = "Choose a photo to upload.";
            return RedirectToPage(new { id, q = Search, p = PageNumber });
        }

        try
        {
            await using var stream = photo.OpenReadStream();
            await sender.Send(new EnrollFaceCommand(id, stream), cancellationToken);
            SuccessMessage = "Photo saved.";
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

        return RedirectToPage(new { id, q = Search, p = PageNumber });
    }

    public async Task<IActionResult> OnPostDeleteFaceAsync(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await sender.Send(new DeleteFaceCommand(id), cancellationToken);
            SuccessMessage = "Photo deleted.";
        }
        catch (PersonNotFoundException)
        {
            return NotFound();
        }
        catch (RecognitionUnavailableException)
        {
            ErrorMessage = "The recognition service is not answering. Nothing was deleted; try again in a moment.";
        }

        return RedirectToPage(new { id, q = Search, p = PageNumber });
    }

    public async Task<IActionResult> OnPostGrantAsync(Guid id, CancellationToken cancellationToken)
    {
        if (!CanChangeAccess)
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            ErrorMessage = "Check the hours and the dates of the access.";
        }
        else
        {
            try
            {
                var days = NewGrant.Days.Aggregate(AccessDays.None, (all, day) => all | day);
                await sender.Send(
                    new GrantAccessCommand(
                        id, NewGrant.ZoneId, days, NewGrant.FromTime, NewGrant.ToTime, NewGrant.ValidFrom, NewGrant.ValidUntil),
                    cancellationToken);
                SuccessMessage = "Access given.";
            }
            catch (PersonNotFoundException)
            {
                return NotFound();
            }
            catch (DomainException ex)
            {
                ErrorMessage = ex.Message;
            }
        }

        return RedirectToPage(null, null, new { id, q = Search, p = PageNumber }, "access");
    }

    public async Task<IActionResult> OnPostRevokeAsync(Guid id, Guid grantId, CancellationToken cancellationToken)
    {
        if (!CanChangeAccess)
        {
            return Forbid();
        }

        try
        {
            await sender.Send(new RevokeAccessCommand(id, grantId), cancellationToken);
            SuccessMessage = "Access removed.";
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }

        return RedirectToPage(null, null, new { id, q = Search, p = PageNumber }, "access");
    }

    private bool CanChangeAccess => User.IsAccessControl() && User.IsInRole(nameof(UserRole.Administrator));

    public async Task<IActionResult> OnPostOpenCaseAsync(Guid id, CancellationToken cancellationToken)
    {
        if (!User.IsPublicSafety())
        {
            return Forbid();
        }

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
                return RedirectToPage(null, null, new { id, q = Search, p = PageNumber }, "cases");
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
        return RedirectToPage("/Persons/Index", new { q = Search, p = PageNumber });
    }

    // The browser sends a time without a zone: it is read as the server's local time.
    private static DateTimeOffset? ToUtc(DateTime? local) =>
        local is { } value ? new DateTimeOffset(value).ToUniversalTime() : null;

    protected virtual async Task<bool> LoadAsync(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            Person = await sender.Send(new GetPersonByIdQuery(id), cancellationToken);
        }
        catch (PersonNotFoundException)
        {
            return false;
        }

        if (User.IsAccessControl())
        {
            Zones = await sender.Send(new ListZonesQuery(), cancellationToken);
            Access = await sender.Send(new ListPersonAccessQuery(id), cancellationToken);
        }
        else
        {
            Cases = await sender.Send(new GetPersonCasesQuery(id), cancellationToken);
        }

        var now = DateTimeOffset.UtcNow;
        var trace = await sender.Send(new GetPersonTraceQuery(id, now.AddDays(-SightingDays), now), cancellationToken);
        Sightings = trace.Sessions
            .SelectMany(session => session.Stops)
            .OrderByDescending(stop => stop.AtUtc)
            .Take(SightingsShown)
            .ToList();
        return true;
    }

    public sealed class NewGrantInput
    {
        public Guid ZoneId { get; set; }

        public List<AccessDays> Days { get; set; } =
            [AccessDays.Monday, AccessDays.Tuesday, AccessDays.Wednesday, AccessDays.Thursday, AccessDays.Friday];

        public TimeOnly? FromTime { get; set; }

        public TimeOnly? ToTime { get; set; }

        public DateOnly? ValidFrom { get; set; }

        public DateOnly? ValidUntil { get; set; }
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
