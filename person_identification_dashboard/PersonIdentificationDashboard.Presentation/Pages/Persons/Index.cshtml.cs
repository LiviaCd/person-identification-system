using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PersonIdentificationDashboard.Application.Common.Models;
using PersonIdentificationDashboard.Application.Persons;
using PersonIdentificationDashboard.Application.Persons.Commands.DeletePerson;
using PersonIdentificationDashboard.Application.Persons.Commands.RegisterPerson;
using PersonIdentificationDashboard.Application.Persons.Queries.ListPersons;
using ValidationException = PersonIdentificationDashboard.Application.Common.Exceptions.ValidationException;

namespace PersonIdentificationDashboard.Presentation.Pages.Persons;

public sealed class IndexModel(ISender sender) : PageModel
{
    private const int PageSize = 10;

    [BindProperty]
    public RegisterPersonInput NewPerson { get; set; } = new();

    public PagedResult<PersonDto> Result { get; private set; } = new([], 0, 1, PageSize);

    [TempData]
    public string? SuccessMessage { get; set; }

    public async Task OnGetAsync(int page = 1, CancellationToken cancellationToken = default)
    {
        Result = await sender.Send(new ListPersonsQuery(page, PageSize), cancellationToken);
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
            await sender.Send(new RegisterPersonCommand(NewPerson.FullName, NewPerson.ExternalReference), cancellationToken);
            SuccessMessage = $"\"{NewPerson.FullName}\" was registered.";
            return RedirectToPage();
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
