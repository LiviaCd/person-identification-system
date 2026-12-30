using PersonIdentificationSystem.Application.Common.Interfaces;
using PersonIdentificationSystem.Application.Identification.Queries.GetIdentificationActivity;
using PersonIdentificationSystem.Domain.Identification;
using Xunit;

namespace PersonIdentificationSystem.Tests;

public sealed class IdentificationActivityTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 15, 10, 0, 0, TimeSpan.Zero);

    private static Task<IdentificationActivityDto> RunAsync(
        TimeZoneInfo zone,
        int days,
        params IdentificationAttempt[] attempts)
    {
        var handler = new GetIdentificationActivityQueryHandler(new FakeAttempts(attempts), new FixedClock(Now));
        return handler.Handle(new GetIdentificationActivityQuery(days, zone), CancellationToken.None);
    }

    [Fact]
    public async Task Returns_one_entry_per_day_ending_today_with_empty_days_at_zero()
    {
        var result = await RunAsync(
            TimeZoneInfo.Utc,
            7,
            IdentificationAttempt.Matched(Guid.NewGuid(), 0.8, Now),
            IdentificationAttempt.NoMatch(0.1, Now.AddDays(-2)));

        Assert.Equal(7, result.Days.Count);
        Assert.Equal(new DateOnly(2026, 12, 9), result.Days[0].Date);
        Assert.Equal(new DateOnly(2026, 12, 15), result.Days[^1].Date);

        Assert.Equal(1, result.Days[^1].Matched);
        Assert.Equal(1, result.Days[4].NoMatch);
        Assert.Equal(0, result.Days[2].Total);
        Assert.Equal(2, result.Total);
        Assert.Equal(1, result.Matched);
    }

    [Fact]
    public async Task Leaves_out_attempts_before_the_first_day()
    {
        var firstDayStart = new DateTimeOffset(2026, 12, 9, 0, 0, 0, TimeSpan.Zero);

        var result = await RunAsync(
            TimeZoneInfo.Utc,
            7,
            IdentificationAttempt.NoMatch(0.1, firstDayStart.AddTicks(-1)),
            IdentificationAttempt.NoMatch(0.1, firstDayStart));

        Assert.Equal(1, result.Total);
        Assert.Equal(1, result.Days[0].NoMatch);
    }

    [Fact]
    public async Task Assigns_attempts_to_the_day_in_the_given_time_zone()
    {
        var plusThree = TimeZoneInfo.CreateCustomTimeZone("plus-three", TimeSpan.FromHours(3), "plus-three", "plus-three");
        var lateEveningUtc = new DateTimeOffset(2026, 12, 14, 22, 30, 0, TimeSpan.Zero); // 01:30 on the 15th, local

        var result = await RunAsync(plusThree, 7, IdentificationAttempt.NoMatch(0.1, lateEveningUtc));

        Assert.Equal(new DateOnly(2026, 12, 15), result.Days[^1].Date);
        Assert.Equal(1, result.Days[^1].NoMatch);
        Assert.Equal(0, result.Days[^2].Total);
    }

    [Fact]
    public async Task Groups_confidence_into_twenty_bins_and_splits_them_by_outcome()
    {
        var result = await RunAsync(
            TimeZoneInfo.Utc,
            7,
            IdentificationAttempt.Matched(Guid.NewGuid(), 0.42, Now),
            IdentificationAttempt.NoMatch(0.41, Now),
            IdentificationAttempt.Matched(Guid.NewGuid(), 1.0, Now),
            IdentificationAttempt.NoMatch(-0.2, Now),
            IdentificationAttempt.NoMatch(null, Now));

        Assert.Equal(20, result.ConfidenceBins.Count);
        Assert.Equal(0.40, result.ConfidenceBins[8].From);
        Assert.Equal(0.45, result.ConfidenceBins[8].To);

        Assert.Equal(1, result.ConfidenceBins[8].Matched);
        Assert.Equal(1, result.ConfidenceBins[8].NoMatch);
        Assert.Equal(1, result.ConfidenceBins[19].Matched);
        Assert.Equal(1, result.ConfidenceBins[0].NoMatch);

        // An attempt without a confidence still counts for its day, but sits in no bin.
        Assert.Equal(5, result.Total);
        Assert.Equal(4, result.ConfidenceBins.Sum(b => b.Total));
    }

    [Fact]
    public void Rejects_a_window_outside_one_to_ninety_days()
    {
        var validator = new GetIdentificationActivityQueryValidator();

        Assert.False(validator.Validate(new GetIdentificationActivityQuery(0, TimeZoneInfo.Utc)).IsValid);
        Assert.False(validator.Validate(new GetIdentificationActivityQuery(91, TimeZoneInfo.Utc)).IsValid);
        Assert.True(validator.Validate(new GetIdentificationActivityQuery(7, TimeZoneInfo.Utc)).IsValid);
    }

    private sealed class FixedClock(DateTimeOffset now) : IDateTimeProvider
    {
        public DateTimeOffset UtcNow => now;
    }

    private sealed class FakeAttempts(IReadOnlyList<IdentificationAttempt> attempts) : IIdentificationAttemptRepository
    {
        public void Add(IdentificationAttempt attempt) => throw new NotSupportedException();

        public Task<IReadOnlyList<IdentificationAttempt>> GetPageAsync(int skip, int take, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(false);

        public Task<int> CountAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<IReadOnlyList<IdentificationAttempt>> GetCameraMatchesAsync(
            Guid personId, DateTimeOffset fromUtc, DateTimeOffset toUtc, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<IdentificationAttempt>> GetSinceAsync(DateTimeOffset sinceUtc, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<IdentificationAttempt>>(
                attempts.Where(a => a.AttemptedAtUtc >= sinceUtc).OrderBy(a => a.AttemptedAtUtc).ToList());
    }
}
