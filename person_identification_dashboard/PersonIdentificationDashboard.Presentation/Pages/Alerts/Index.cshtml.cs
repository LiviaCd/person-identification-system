using Microsoft.AspNetCore.Mvc.RazorPages;
using PersonIdentificationDashboard.Application.Patterns.Behavioral.Observer;

namespace PersonIdentificationDashboard.Presentation.Pages.Alerts;

public sealed class IndexModel(AlertStore store) : PageModel
{
    public IReadOnlyList<CaseAlert> Alerts { get; private set; } = [];

    public void OnGet() => Alerts = store.Latest();
}
