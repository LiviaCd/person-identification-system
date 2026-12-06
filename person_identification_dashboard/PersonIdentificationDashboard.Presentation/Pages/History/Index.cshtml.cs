using MediatR;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PersonIdentificationDashboard.Application.Common.Models;
using PersonIdentificationDashboard.Application.Identification.Queries.GetIdentificationHistory;
using PersonIdentificationDashboard.Application.Persons.Queries.GetPersonById;
using PersonIdentificationDashboard.Domain.Exceptions;

namespace PersonIdentificationDashboard.Presentation.Pages.History;

public sealed class IndexModel(ISender sender) : PageModel
{
    private const int PageSize = 20;

    public PagedResult<IdentificationAttemptDto> Result { get; private set; } = new([], 0, 1, PageSize);

    public Dictionary<Guid, string> MatchedPersonNames { get; private set; } = [];

    public async Task OnGetAsync(int page = 1, CancellationToken cancellationToken = default)
    {
        Result = await sender.Send(new GetIdentificationHistoryQuery(page, PageSize), cancellationToken);

        var matchedIds = Result.Items
            .Where(a => a.MatchedPersonId.HasValue)
            .Select(a => a.MatchedPersonId!.Value)
            .Distinct();

        foreach (var personId in matchedIds)
        {
            try
            {
                var person = await sender.Send(new GetPersonByIdQuery(personId), cancellationToken);
                MatchedPersonNames[personId] = person.FullName;
            }
            catch (PersonNotFoundException)
            {
                MatchedPersonNames[personId] = "Deleted person";
            }
        }
    }
}
