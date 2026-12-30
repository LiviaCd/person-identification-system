using PersonIdentificationSystem.Domain.Patterns.Behavioral.ChainOfResponsibility;
using PersonIdentificationSystem.Domain.Patterns.Behavioral.ChainOfResponsibility.Handlers;
using PersonIdentificationSystem.Domain.Tracing;
using Xunit;

namespace PersonIdentificationSystem.Tests;

public sealed class TracePipelineTests
{
    private static readonly Guid Person = Guid.NewGuid();
    private static readonly DateTimeOffset T0 = new(2026, 12, 30, 9, 0, 0, TimeSpan.Zero);

    private sealed class FixedTravelTimes(TimeSpan time) : ICameraTravelTimes
    {
        public TimeSpan MinimumBetween(string fromCamera, string toCamera) =>
            fromCamera == toCamera ? TimeSpan.Zero : time;
    }

    private static Sighting At(string camera, int seconds, double confidence = 0.9) =>
        new(Person, camera, T0.AddSeconds(seconds), confidence);

    private static TracePipeline Full(TimeSpan travel) =>
        new TracePipelineBuilder()
            .Use(new ConfidenceFilterHandler(0.8))
            .Use(new DeduplicationHandler(TimeSpan.FromSeconds(10)))
            .Use(new ChronologicalOrderHandler())
            .Use(new PlausibilityHandler(new FixedTravelTimes(travel)))
            .Use(new SessionSplitHandler(TimeSpan.FromMinutes(15)))
            .Use(new TraceAssemblyHandler())
            .Build();

    [Fact]
    public async Task Builds_an_ordered_trace_from_unordered_sightings()
    {
        var ctx = await Full(TimeSpan.FromSeconds(5)).RunAsync(
            new TraceContext(Person, [At("hall", 60), At("gate", 0), At("lab", 120)]));

        Assert.Equal(["gate", "hall", "lab"], ctx.Result!.Sightings.Select(s => s.Camera));
    }

    [Fact]
    public async Task Weak_matches_are_rejected_with_a_reason()
    {
        var ctx = await Full(TimeSpan.Zero).RunAsync(new TraceContext(Person, [At("gate", 0), At("hall", 60, 0.3)]));

        var rejected = Assert.Single(ctx.Rejected);
        Assert.Equal(nameof(ConfidenceFilterHandler), rejected.Handler);
        Assert.Single(ctx.Result!.Sightings);
    }

    [Fact]
    public async Task Repeats_on_the_same_camera_keep_the_most_confident()
    {
        var ctx = await Full(TimeSpan.Zero).RunAsync(
            new TraceContext(Person, [At("gate", 0, 0.85), At("gate", 3, 0.95)]));

        Assert.Equal(0.95, Assert.Single(ctx.Result!.Sightings).Confidence);
        Assert.Single(ctx.Rejected);
    }

    [Fact]
    public async Task An_impossible_jump_between_cameras_is_dropped()
    {
        var ctx = await Full(TimeSpan.FromMinutes(2)).RunAsync(
            new TraceContext(Person, [At("gate", 0), At("lab", 30), At("hall", 300)]));

        Assert.Equal(["gate", "hall"], ctx.Result!.Sightings.Select(s => s.Camera));
        Assert.Contains(ctx.Rejected, r => r.Handler == nameof(PlausibilityHandler));
    }

    [Fact]
    public async Task A_long_gap_starts_a_new_session()
    {
        var ctx = await Full(TimeSpan.Zero).RunAsync(
            new TraceContext(Person, [At("gate", 0), At("hall", 60), At("lab", 3600)]));

        Assert.Equal(2, ctx.Result!.Sessions.Count);
    }

    [Fact]
    public async Task The_chain_stops_when_no_sighting_survives_the_first_handler()
    {
        var ctx = await Full(TimeSpan.Zero).RunAsync(new TraceContext(Person, [At("gate", 0, 0.1)]));

        Assert.Null(ctx.Result);
    }
}
