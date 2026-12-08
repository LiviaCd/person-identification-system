using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PersonIdentificationDashboard.Application.Identification.Queries.GetIdentificationHistory;
using PersonIdentificationDashboard.Application.Persons;
using PersonIdentificationDashboard.Application.Persons.Queries.ListPersons;
using PersonIdentificationDashboard.Presentation.Auth;

namespace PersonIdentificationDashboard.Presentation.Pages;

public sealed class IndexModel(ISender sender, IAuthorizationService authorization) : PageModel
{
    public bool CanSeeBiometrics { get; private set; }

    public int TotalPersons { get; private set; }

    public int TotalIdentifications { get; private set; }

    public int MatchedIdentifications { get; private set; }

    public int MatchRatePercent => TotalIdentifications == 0
        ? 0
        : (int)Math.Round(MatchedIdentifications * 100.0 / TotalIdentifications);

    public IReadOnlyList<PersonDto> RecentPersons { get; private set; } = [];

    public IReadOnlyList<IdentificationAttemptDto> RecentAttempts { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        CanSeeBiometrics = (await authorization.AuthorizeAsync(User, Policies.Biometrics)).Succeeded;
        if (!CanSeeBiometrics)
        {
            return;
        }

        var persons = await sender.Send(new ListPersonsQuery(Page: 1, PageSize: 5), cancellationToken);
        TotalPersons = persons.TotalCount;
        RecentPersons = persons.Items;

        var history = await sender.Send(new GetIdentificationHistoryQuery(Page: 1, PageSize: 5), cancellationToken);
        TotalIdentifications = history.TotalCount;
        RecentAttempts = history.Items;
        MatchedIdentifications = history.Items.Count(a => a.Outcome == "Matched");

        if (TotalIdentifications > RecentAttempts.Count)
        {
            // Match rate should reflect more than just the 5 most recent attempts,
            // capped at the query's max page size.
            var sampleSize = Math.Min(TotalIdentifications, 100);
            var sample = await sender.Send(new GetIdentificationHistoryQuery(Page: 1, PageSize: sampleSize), cancellationToken);
            MatchedIdentifications = sample.Items.Count(a => a.Outcome == "Matched");
        }
    }
}
