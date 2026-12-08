using System.Security.Claims;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PersonIdentificationDashboard.Application.Patterns.Behavioral.Observer;
using PersonIdentificationDashboard.Application.Patterns.Behavioral.Strategy;
using PersonIdentificationDashboard.Domain.Users;

namespace PersonIdentificationDashboard.Presentation.Pages.Alerts;

public sealed class IndexModel(AlertStore store, IEnumerable<IAlertViewStrategy> strategies) : PageModel
{
    public IReadOnlyList<AlertViewDto> Alerts { get; private set; } = [];

    public void OnGet()
    {
        // A role without a strategy sees nothing.
        var strategy = Enum.TryParse<UserRole>(User.FindFirstValue(ClaimTypes.Role), out var role)
            ? strategies.FirstOrDefault(s => s.Handles(role))
            : null;

        Alerts = strategy?.Apply(store.Latest()) ?? [];
    }
}
