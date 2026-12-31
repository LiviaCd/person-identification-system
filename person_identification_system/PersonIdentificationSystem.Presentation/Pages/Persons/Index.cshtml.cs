using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PersonIdentificationSystem.Application.Common.Models;
using PersonIdentificationSystem.Application.Persons;
using PersonIdentificationSystem.Application.Persons.Commands.DeletePerson;
using PersonIdentificationSystem.Application.Persons.Queries.ListPersons;

namespace PersonIdentificationSystem.Presentation.Pages.Persons;

public sealed class IndexModel(ISender sender) : PageModel
{
    private const int PageSize = 12;

    [BindProperty(SupportsGet = true, Name = "q")]
    public string? Search { get; set; }

    /// <summary>"page" is taken by Razor Pages for the path of the page, so the number travels as "p".</summary>
    [BindProperty(SupportsGet = true, Name = "p")]
    public int PageNumber { get; set; } = 1;

    public PagedResult<PersonDto> Result { get; private set; } = new([], 0, 1, PageSize);

    [TempData]
    public string? SuccessMessage { get; set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Result = await sender.Send(new ListPersonsQuery(Math.Max(1, PageNumber), PageSize, Search), cancellationToken);
    }

    public async Task<IActionResult> OnPostDeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeletePersonCommand(id), cancellationToken);
        SuccessMessage = "Person removed.";
        return BackToList();
    }

    // Stay on the same page of the same search.
    private RedirectToPageResult BackToList() => RedirectToPage(new { q = Search, p = PageNumber });
}
