using System.ComponentModel.DataAnnotations;
using System.Globalization;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PersonIdentificationSystem.Application.Common.Interfaces;
using PersonIdentificationSystem.Application.Identification.Queries.GetPersonTrace;
using PersonIdentificationSystem.Application.Persons;
using PersonIdentificationSystem.Application.Persons.Queries.GetPersonById;
using PersonIdentificationSystem.Domain.Exceptions;

namespace PersonIdentificationSystem.Presentation.Pages.Persons;

public sealed class TraceModel(ISender sender, IDateTimeProvider clock) : PageModel
{
    public PersonDto Person { get; private set; } = null!;

    public PersonTraceDto Trace { get; private set; } = new(Guid.Empty, [], []);

    /// <summary>Local time, as the browser's datetime-local box sends it. Empty means the last 24 hours.</summary>
    [BindProperty(SupportsGet = true)]
    public DateTime? From { get; set; }

    [BindProperty(SupportsGet = true)]
    public DateTime? To { get; set; }

    [BindProperty(SupportsGet = true), Range(0, 1)]
    public double MinConfidence { get; set; } = 0.8;

    public string? Error { get; private set; }

    public string FromText => FormatInput(FromUtc);

    public string ToText => FormatInput(ToUtc);

    private DateTimeOffset ToUtc => To is { } to ? new DateTimeOffset(to).ToUniversalTime() : clock.UtcNow;

    private DateTimeOffset FromUtc => From is { } from ? new DateTimeOffset(from).ToUniversalTime() : ToUtc.AddHours(-24);

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            Person = await sender.Send(new GetPersonByIdQuery(id), cancellationToken);
            Trace = await sender.Send(new GetPersonTraceQuery(id, FromUtc, ToUtc, MinConfidence), cancellationToken);
        }
        catch (PersonNotFoundException)
        {
            return NotFound();
        }
        catch (Application.Common.Exceptions.ValidationException ex)
        {
            Error = string.Join(" ", ex.Errors.SelectMany(e => e.Value));
            Person ??= await sender.Send(new GetPersonByIdQuery(id), cancellationToken);
        }

        return Page();
    }

    private static string FormatInput(DateTimeOffset utc) =>
        utc.ToLocalTime().ToString("yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture);
}
