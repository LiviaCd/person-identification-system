using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PersonIdentificationSystem.Application.Common.Models;
using PersonIdentificationSystem.Application.Faces.Commands.EnrollFace;
using PersonIdentificationSystem.Application.Persons;
using PersonIdentificationSystem.Application.Persons.Commands.DeletePerson;
using PersonIdentificationSystem.Application.Persons.Commands.RegisterPerson;
using PersonIdentificationSystem.Application.Persons.Queries.ListPersons;
using FaceNotDetectedException = PersonIdentificationSystem.Application.Common.Exceptions.FaceNotDetectedException;
using ValidationException = PersonIdentificationSystem.Application.Common.Exceptions.ValidationException;

namespace PersonIdentificationSystem.Presentation.Pages.Persons;

public sealed class IndexModel(ISender sender) : PageModel
{
    private const int PageSize = 10;

    [BindProperty]
    public RegisterPersonInput NewPerson { get; set; } = new();

    /// <summary>Optional photo sent with the form, so a person is registered and enrolled in one step.</summary>
    [BindProperty]
    public IFormFile? Photo { get; set; }

    [BindProperty(SupportsGet = true, Name = "q")]
    public string? Search { get; set; }

    public PagedResult<PersonDto> Result { get; private set; } = new([], 0, 1, PageSize);

    [TempData]
    public string? SuccessMessage { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task OnGetAsync(int page = 1, CancellationToken cancellationToken = default)
    {
        Result = await sender.Send(new ListPersonsQuery(page, PageSize, Search), cancellationToken);
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            Result = await sender.Send(new ListPersonsQuery(1, PageSize), cancellationToken);
            return Page();
        }

        try
        {
            var personId = await sender.Send(
                new RegisterPersonCommand(NewPerson.FullName, NewPerson.ExternalReference), cancellationToken);

            if (Photo is not { Length: > 0 })
            {
                SuccessMessage = $"\"{NewPerson.FullName}\" was registered. Add a photo to make them recognizable.";
                return RedirectToPage("/Persons/Details", new { id = personId });
            }

            // The person exists from here on. If the photo fails, they land on the details page to try another.
            try
            {
                await using var stream = Photo.OpenReadStream();
                await sender.Send(new EnrollFaceCommand(personId, stream), cancellationToken);
                SuccessMessage = $"\"{NewPerson.FullName}\" was registered and can now be recognized.";
            }
            catch (FaceNotDetectedException)
            {
                ErrorMessage = $"\"{NewPerson.FullName}\" was registered, but no face could be detected in that photo. Try a clearer, front-facing shot.";
            }

            return RedirectToPage("/Persons/Details", new { id = personId });
        }
        catch (ValidationException ex)
        {
            foreach (var (key, messages) in ex.Errors)
            {
                foreach (var message in messages)
                {
                    ModelState.AddModelError($"{nameof(NewPerson)}.{key}", message);
                }
            }

            Result = await sender.Send(new ListPersonsQuery(1, PageSize), cancellationToken);
            return Page();
        }
    }

    public async Task<IActionResult> OnPostDeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeletePersonCommand(id), cancellationToken);
        SuccessMessage = "Person removed.";
        return RedirectToPage();
    }

    public sealed class RegisterPersonInput
    {
        [Required(ErrorMessage = "A full name is required.")]
        [StringLength(200)]
        public string FullName { get; set; } = string.Empty;

        [StringLength(100)]
        public string? ExternalReference { get; set; }
    }
}
