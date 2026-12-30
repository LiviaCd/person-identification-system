using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PersonIdentificationSystem.Application.Common.Models;
using PersonIdentificationSystem.Application.Persons;
using PersonIdentificationSystem.Application.Persons.Queries.ListPersons;

namespace PersonIdentificationSystem.Presentation.Pages.Trace;

/// <summary>Pick the person whose trace to open.</summary>
public sealed class IndexModel(ISender sender) : PageModel
{
    private const int PageSize = 10;

    public PagedResult<PersonDto> Result { get; private set; } = new([], 0, 1, PageSize);

    [BindProperty(SupportsGet = true, Name = "q")]
    public string? Search { get; set; }

    public async Task OnGetAsync(int page = 1, CancellationToken cancellationToken = default)
    {
        Result = await sender.Send(new ListPersonsQuery(page, PageSize, Search), cancellationToken);
    }
}
