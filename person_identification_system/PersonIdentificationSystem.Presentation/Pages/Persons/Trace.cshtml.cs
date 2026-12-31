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

    /// <summary>Every stop in time order, as the trace screen reads them (JSON). Times are server local.</summary>
    public string StopsJson => System.Text.Json.JsonSerializer.Serialize(
        Trace.Sessions.SelectMany((session, visit) => session.Stops.Select(stop => new
        {
            visit,
            camera = stop.Camera,
            at = stop.AtUtc.ToUnixTimeSeconds(),
            date = stop.AtUtc.ToLocalTime().ToString("MMM d", CultureInfo.InvariantCulture),
            clock = stop.AtUtc.ToLocalTime().ToString("HH:mm:ss", CultureInfo.InvariantCulture),
            confidence = stop.Confidence,
            latitude = stop.Latitude,
            longitude = stop.Longitude,
        })));

    /// <summary>The preset period in hours that ends now and matches the filter; null for a custom period.</summary>
    public int? PresetHours
    {
        get
        {
            if ((clock.UtcNow - ToUtc).Duration() > TimeSpan.FromMinutes(5))
            {
                return null;
            }

            var hours = (ToUtc - FromUtc).TotalHours;
            return Presets.Cast<int?>().FirstOrDefault(preset => Math.Abs(hours - preset!.Value) < 0.02);
        }
    }

    public static IReadOnlyList<int> Presets { get; } = [1, 24, 168];

    public string PresetFrom(int hours) => FormatInput(clock.UtcNow.AddHours(-hours));

    public string PresetTo => FormatInput(clock.UtcNow);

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
