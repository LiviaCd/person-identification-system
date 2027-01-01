using MediatR;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PersonIdentificationSystem.Application.Access;
using PersonIdentificationSystem.Application.Access.Queries.ListAccessEvents;
using PersonIdentificationSystem.Application.Common.Models;

namespace PersonIdentificationSystem.Presentation.Pages.AccessLog;

public sealed class IndexModel(ISender sender) : PageModel
{
    public PagedResult<AccessEventDto> Result { get; private set; } = new([], 0, 1, 25);

    public async Task OnGetAsync(int p = 1, CancellationToken cancellationToken = default) =>
        Result = await sender.Send(new ListAccessEventsQuery(p), cancellationToken);
}
