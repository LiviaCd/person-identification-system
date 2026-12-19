using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PersonIdentificationDashboard.Application.Patterns.Behavioral.Strategy;
using PersonIdentificationDashboard.Contracts.Alerts;
using PersonIdentificationDashboard.Domain.Cases;
using PersonIdentificationDashboard.Domain.Faces;
using PersonIdentificationDashboard.Domain.Users;

namespace PersonIdentificationDashboard.Presentation.Pages.Alerts;

public sealed class IndexModel(IAlertFeed feed, IEnumerable<IAlertViewStrategy> strategies) : PageModel
{
    public IReadOnlyList<AlertViewDto> Alerts { get; private set; } = [];

    /// <summary>True when the service cannot be asked, which must not look like "no alerts".</summary>
    public bool IsUnavailable { get; private set; }

    public int WantedCount => Alerts.Count(a => a.Type == CaseType.Wanted);

    public int MissingCount => Alerts.Count(a => a.Type == CaseType.Missing);

    /// <summary>False for roles that only learn that a possible match happened, so there is nothing to filter by.</summary>
    public bool HasCaseTypes => Alerts.Any(a => a.Type is not null);

    /// <summary>Confidence at which a face counts as a match; marked on every confidence bar.</summary>
    public double MatchThreshold => FaceMatcher.DefaultMatchThreshold;

    public Task OnGetAsync() => LoadAsync();

    /// <summary>Just the list, for the page to refresh itself without reloading.</summary>
    public async Task<PartialViewResult> OnGetListAsync()
    {
        await LoadAsync();
        Response.Headers.CacheControl = "no-store";
        return Partial("_AlertList", this);
    }

    /// <summary>Identifies an alert across refreshes, so the page can tell a new one from a known one.</summary>
    public static string KeyOf(AlertViewDto alert) =>
        alert.PersonId is { } personId
            ? $"{alert.ReferenceNumber}|{personId}|{alert.Source}|{alert.Camera}"
            : $"anonymous|{alert.Source}|{alert.Camera}|{alert.LastSeenAt.ToUnixTimeSeconds()}";

    public static string AgoText(DateTimeOffset at, DateTimeOffset now)
    {
        var elapsed = now - at;
        if (elapsed < TimeSpan.FromMinutes(1)) return "Just now";
        if (elapsed < TimeSpan.FromHours(1)) return $"{(int)elapsed.TotalMinutes} min ago";
        if (elapsed < TimeSpan.FromDays(1)) return $"{(int)elapsed.TotalHours} h ago";
        return at.ToLocalTime().ToString("MMM d", CultureInfo.InvariantCulture);
    }

    private async Task LoadAsync()
    {
        // A role without a strategy sees nothing.
        var strategy = Enum.TryParse<UserRole>(User.FindFirstValue(ClaimTypes.Role), out var role)
            ? strategies.FirstOrDefault(s => s.Handles(role))
            : null;

        try
        {
            Alerts = strategy?.Apply(await feed.LatestAsync(HttpContext.RequestAborted)) ?? [];
        }
        catch (AlertsUnavailableException)
        {
            IsUnavailable = true;
        }
    }
}
