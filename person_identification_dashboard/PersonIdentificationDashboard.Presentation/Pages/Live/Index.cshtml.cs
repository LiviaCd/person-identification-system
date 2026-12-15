using Microsoft.AspNetCore.Mvc.RazorPages;
using PersonIdentificationDashboard.Domain.Faces;

namespace PersonIdentificationDashboard.Presentation.Pages.Live;

public sealed class IndexModel : PageModel
{
    /// <summary>Confidence at which a face counts as a match; the page marks it on every confidence bar.</summary>
    public double MatchThreshold => FaceMatcher.DefaultMatchThreshold;

    public void OnGet()
    {
    }
}
