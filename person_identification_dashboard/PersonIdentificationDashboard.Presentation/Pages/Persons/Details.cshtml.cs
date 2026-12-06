using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PersonIdentificationDashboard.Application.Common.Exceptions;
using PersonIdentificationDashboard.Application.Faces.Commands.EnrollFace;
using PersonIdentificationDashboard.Application.Persons;
using PersonIdentificationDashboard.Application.Persons.Commands.DeletePerson;
using PersonIdentificationDashboard.Application.Persons.Queries.GetPersonById;
using PersonIdentificationDashboard.Domain.Exceptions;

namespace PersonIdentificationDashboard.Presentation.Pages.Persons;

public sealed class DetailsModel(ISender sender) : PageModel
{
    public PersonDto Person { get; private set; } = null!;

    [TempData]
    public string? SuccessMessage { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            Person = await sender.Send(new GetPersonByIdQuery(id), cancellationToken);
            return Page();
        }
        catch (PersonNotFoundException)
        {
            return NotFound();
        }
    }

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
        catch (FaceNotDetectedException)
        {
            ErrorMessage = "No face could be detected in that photo. Try a clearer, front-facing shot.";
        }

        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostDeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeletePersonCommand(id), cancellationToken);
        return RedirectToPage("/Persons/Index");
    }
}
