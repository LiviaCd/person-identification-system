using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PersonIdentificationDashboard.Application.Identification.Queries.GetIdentificationActivity;
using PersonIdentificationDashboard.Application.Identification.Queries.GetIdentificationHistory;
using PersonIdentificationDashboard.Application.Persons;
using PersonIdentificationDashboard.Application.Persons.Queries.ListPersons;
using PersonIdentificationDashboard.Domain.Faces;
using PersonIdentificationDashboard.Presentation.Auth;
using PersonIdentificationDashboard.Presentation.Charts;

namespace PersonIdentificationDashboard.Presentation.Pages;

public sealed class IndexModel(ISender sender, IAuthorizationService authorization) : PageModel
{
    /// <summary>Every figure and chart on the page covers this many days, today included.</summary>
    public const int ActivityDays = 7;

    public bool CanSeeBiometrics { get; private set; }

    public int TotalPersons { get; private set; }

    public int TotalIdentifications { get; private set; }

    public IdentificationActivityDto Activity { get; private set; } = new([], [], FaceMatcher.DefaultMatchThreshold);

    public ChartScale DayScale { get; private set; } = ChartScale.For(0);

    public ChartScale ConfidenceScale { get; private set; } = ChartScale.For(0);

    /// <summary>Share of matches among the attempts of the last <see cref="ActivityDays"/> days.</summary>
    public int MatchRatePercent => Activity.Total == 0
        ? 0
        : (int)Math.Round(Activity.Matched * 100.0 / Activity.Total);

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

        Activity = await sender.Send(new GetIdentificationActivityQuery(ActivityDays, TimeZoneInfo.Local), cancellationToken);
        DayScale = ChartScale.For(Activity.Days.Max(d => d.Total));
        ConfidenceScale = ChartScale.For(Activity.ConfidenceBins.Max(b => b.Total));
    }
}
