using MediatR;
using PersonIdentificationDashboard.Application.Common.Interfaces;
using PersonIdentificationDashboard.Domain.Faces;
using PersonIdentificationDashboard.Domain.Identification;

namespace PersonIdentificationDashboard.Application.Identification.Queries.GetIdentificationActivity;

public sealed class GetIdentificationActivityQueryHandler(
    IIdentificationAttemptRepository attemptRepository,
    IDateTimeProvider dateTimeProvider)
    : IRequestHandler<GetIdentificationActivityQuery, IdentificationActivityDto>
{
    public const int ConfidenceBinCount = 20;

    public async Task<IdentificationActivityDto> Handle(
        GetIdentificationActivityQuery request,
        CancellationToken cancellationToken)
    {
        var zone = request.TimeZone;
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(dateTimeProvider.UtcNow, zone).DateTime);
        var firstDay = today.AddDays(-(request.Days - 1));

        var attempts = await attemptRepository.GetSinceAsync(StartOfDayUtc(firstDay, zone), cancellationToken);

        var matchedPerDay = new int[request.Days];
        var noMatchPerDay = new int[request.Days];
        var matchedPerBin = new int[ConfidenceBinCount];
        var noMatchPerBin = new int[ConfidenceBinCount];

        foreach (var attempt in attempts)
        {
            var matched = attempt.Outcome == IdentificationOutcome.Matched;

            var day = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(attempt.AttemptedAtUtc, zone).DateTime);
            var dayIndex = day.DayNumber - firstDay.DayNumber;
            if (dayIndex < 0 || dayIndex >= request.Days)
            {
                continue;
            }

            (matched ? matchedPerDay : noMatchPerDay)[dayIndex]++;

            if (attempt.Confidence is { } confidence)
            {
                var bin = Math.Clamp((int)Math.Floor(confidence * ConfidenceBinCount), 0, ConfidenceBinCount - 1);
                (matched ? matchedPerBin : noMatchPerBin)[bin]++;
            }
        }

        var days = Enumerable.Range(0, request.Days)
            .Select(i => new DailyActivityDto(firstDay.AddDays(i), matchedPerDay[i], noMatchPerDay[i]))
            .ToList();

        var width = 1.0 / ConfidenceBinCount;
        var bins = Enumerable.Range(0, ConfidenceBinCount)
            .Select(i => new ConfidenceBinDto(
                Math.Round(i * width, 2),
                Math.Round((i + 1) * width, 2),
                matchedPerBin[i],
                noMatchPerBin[i]))
            .ToList();

        return new IdentificationActivityDto(days, bins, FaceMatcher.DefaultMatchThreshold);
    }

    /// <summary>Midnight at the start of a local day. Skips the hour a clock change may remove at midnight.</summary>
    private static DateTimeOffset StartOfDayUtc(DateOnly day, TimeZoneInfo zone)
    {
        var local = day.ToDateTime(TimeOnly.MinValue);
        if (zone.IsInvalidTime(local))
        {
            local = local.AddHours(1);
        }

        return new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(local, zone), TimeSpan.Zero);
    }
}
