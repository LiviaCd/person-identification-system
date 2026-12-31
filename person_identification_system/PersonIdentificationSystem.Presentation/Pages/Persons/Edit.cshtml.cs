using MediatR;
using Microsoft.AspNetCore.Mvc;
using PersonIdentificationSystem.Application.Persons.Commands.UpdatePerson;
using PersonIdentificationSystem.Domain.Exceptions;
using PersonIdentificationSystem.Domain.Persons;
using PersonIdentificationSystem.Domain.Users;
using ValidationException = PersonIdentificationSystem.Application.Common.Exceptions.ValidationException;

namespace PersonIdentificationSystem.Presentation.Pages.Persons;

/// <summary>Everything about one person, with the name and the reference open for editing.</summary>
public sealed class EditModel(ISender sender, IUserRepository users) : DetailsModel(sender, users)
{
    [BindProperty]
    public string? FullName { get; set; }

    [BindProperty]
    public string? ExternalReference { get; set; }

    [BindProperty]
    public DateOnly? DateOfBirth { get; set; }

    [BindProperty]
    public Gender? Gender { get; set; }

    public async Task<IActionResult> OnPostAsync(Guid id, CancellationToken cancellationToken)
    {
        // A date that could not be read must not be saved as "no date".
        if (!ModelState.IsValid)
        {
            return await LoadAsync(id, cancellationToken) ? Page() : NotFound();
        }

        try
        {
            await Sender.Send(new UpdatePersonCommand(id, FullName ?? string.Empty, ExternalReference, DateOfBirth, Gender), cancellationToken);
            SuccessMessage = "Changes saved.";
            return RedirectToPage("/Persons/Index", new { q = Search, p = PageNumber });
        }
        catch (PersonNotFoundException)
        {
            return NotFound();
        }
        catch (ValidationException ex)
        {
            foreach (var (key, messages) in ex.Errors)
            {
                foreach (var message in messages)
                {
                    ModelState.AddModelError(key, message);
                }
            }

            return await LoadAsync(id, cancellationToken) ? Page() : NotFound();
        }
    }

    protected override async Task<bool> LoadAsync(Guid id, CancellationToken cancellationToken)
    {
        if (!await base.LoadAsync(id, cancellationToken))
        {
            return false;
        }

        // Keep what was typed when the form comes back with errors.
        FullName ??= Person.FullName;
        ExternalReference ??= Person.ExternalReference;
        if (HttpMethods.IsGet(Request.Method))
        {
            DateOfBirth = Person.DateOfBirth;
            Gender = Person.Gender;
        }

        return true;
    }
}
