using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PersonIdentificationSystem.Domain.Persons;
using PersonIdentificationSystem.Application.Faces.Commands.EnrollFace;
using PersonIdentificationSystem.Application.Persons.Commands.RegisterPerson;
using FaceNotDetectedException = PersonIdentificationSystem.Application.Common.Exceptions.FaceNotDetectedException;
using ValidationException = PersonIdentificationSystem.Application.Common.Exceptions.ValidationException;

namespace PersonIdentificationSystem.Presentation.Pages.Persons;

public sealed class RegisterModel(ISender sender) : PageModel
{
    [BindProperty]
    public RegisterPersonInput NewPerson { get; set; } = new();

    /// <summary>Optional photo sent with the form, so a person is registered and enrolled in one step.</summary>
    [BindProperty]
    public IFormFile? Photo { get; set; }

    [TempData]
    public string? SuccessMessage { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        try
        {
            var personId = await sender.Send(
                new RegisterPersonCommand(NewPerson.FullName, NewPerson.ExternalReference, NewPerson.DateOfBirth, NewPerson.Gender), cancellationToken);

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

            return Page();
        }
    }

    public sealed class RegisterPersonInput
    {
        [Required(ErrorMessage = "A full name is required.")]
        [StringLength(200)]
        public string FullName { get; set; } = string.Empty;

        [StringLength(100)]
        public string? ExternalReference { get; set; }

        public DateOnly? DateOfBirth { get; set; }

        public Gender? Gender { get; set; }
    }
}
