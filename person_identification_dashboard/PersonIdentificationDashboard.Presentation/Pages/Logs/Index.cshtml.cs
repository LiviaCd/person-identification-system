using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PersonIdentificationDashboard.Presentation.Logging;

namespace PersonIdentificationDashboard.Presentation.Pages.Logs;

public sealed class IndexModel(InMemoryLogStore store) : PageModel
{
    private static readonly string[] LivePrefixes = ["Tracker:", "Timing:"];

    [BindProperty(SupportsGet = true)]
    public bool LiveOnly { get; set; }

    public IReadOnlyList<LogEntry> Entries { get; private set; } = [];

    public void OnGet() =>
        Entries = store.Latest()
            .Where(e => !LiveOnly || LivePrefixes.Any(p => e.Message.StartsWith(p, StringComparison.Ordinal)))
            .ToList();
}
