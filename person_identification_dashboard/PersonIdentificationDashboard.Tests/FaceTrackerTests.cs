using PersonIdentificationDashboard.Application.Common.Interfaces;
using PersonIdentificationDashboard.Application.Identification;
using Xunit;

namespace PersonIdentificationDashboard.Tests;

public sealed class FaceTrackerTests
{
    private static readonly DateTimeOffset Start = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly Guid Maria = Guid.NewGuid();
    private static readonly Guid Ion = Guid.NewGuid();

    private readonly FaceTracker _tracker = new();

    private static DateTimeOffset At(double seconds) => Start.AddSeconds(seconds);

    private static DetectedFace Face(float x) => new(new FaceBox(x, 100, 100, 100), []);

    private void See(double seconds, params float[] xs) => _tracker.Update(xs.Select(Face).ToArray(), At(seconds));

    private FaceTracker.IdentificationRequest? Next(double seconds) => _tracker.NextToIdentify(At(seconds), _ => true);

    private void Identify(double seconds, Guid? person, double confidence = 0.8) =>
        Assert.True(_tracker.Assign(Next(seconds)!, person, person?.ToString(), confidence, At(seconds)));

    /// <summary>Sees a motionless face often enough that its track is not dropped.</summary>
    private void Stay(double from, double to, float x)
    {
        for (var t = from; t <= to; t += 0.5)
        {
            See(t, x);
        }
    }

    private IReadOnlyList<TrackedFaceDto> Visible() => _tracker.Visible(1000, 1000);

    [Fact]
    public void FirstResultNamesTheFace()
    {
        See(0, 100);
        Assert.True(Assert.Single(Visible()).IsPending);

        Identify(0, Maria);

        Assert.Equal(Maria, Assert.Single(Visible()).PersonId);
    }

    [Fact]
    public void OneDifferentResultKeepsTheNameAndRechecksAtOnce()
    {
        See(0, 100);
        Identify(0, Maria);
        Stay(0.5, 3, 100);

        Identify(3, null);

        Assert.Equal(Maria, Assert.Single(Visible()).PersonId);
        Assert.NotNull(Next(3));
    }

    [Fact]
    public void TwoDifferentResultsChangeTheName()
    {
        See(0, 100);
        Identify(0, Maria);
        Stay(0.5, 3, 100);

        Identify(3, Ion);
        Identify(3.1, Ion);

        Assert.Equal(Ion, Assert.Single(Visible()).PersonId);
    }

    [Fact]
    public void ShortGapKeepsTheTrackButTrustsTheNextResult()
    {
        See(0, 100);
        Identify(0, Maria);
        var id = Visible()[0].TrackId;

        See(0.2);
        See(0.6, 100);

        Assert.Equal(id, Visible()[0].TrackId);
        Assert.Equal(Maria, Visible()[0].PersonId);
        Identify(0.6, Ion);
        Assert.Equal(Ion, Visible()[0].PersonId);
    }

    [Fact]
    public void BriefGapKeepsTheResultInProgressAndVerifiesItAgain()
    {
        See(0, 100);
        var request = Next(0)!;
        See(0.1);
        See(0.2, 100);

        Assert.True(_tracker.Assign(request, Maria, "Maria", 0.8, At(0.4)));

        Assert.Equal(Maria, Assert.Single(Visible()).PersonId);
        Identify(0.4, Ion); // the check made after the gap overrules at once
        Assert.Equal(Ion, Assert.Single(Visible()).PersonId);
    }

    [Fact]
    public void LongerGapDiscardsTheResultInProgress()
    {
        See(0, 100);
        var request = Next(0)!;
        See(0.1);
        See(0.7, 100);

        Assert.False(_tracker.Assign(request, Maria, "Maria", 0.8, At(0.8)));
    }

    [Fact]
    public void FlickeringDetectionStillGetsAName()
    {
        See(0, 100);
        var request = Next(0)!;
        for (var i = 1; i <= 4; i++)
        {
            See(i * 0.1, i % 3 == 2 ? [] : [100f]);
        }

        Assert.True(_tracker.Assign(request, Maria, "Maria", 0.8, At(0.4)));
        Assert.Equal(Maria, Assert.Single(Visible()).PersonId);
    }

    [Fact]
    public void LongGapStartsANewTrack()
    {
        See(0, 100);
        var id = Visible()[0].TrackId;

        See(0.1);
        See(1.5, 100);

        Assert.NotEqual(id, Visible()[0].TrackId);
    }

    [Fact]
    public void ProcessingStallKeepsTheNameAndRechecks()
    {
        See(0, 100);
        Identify(0, Maria);
        var id = Visible()[0].TrackId;

        See(2, 100);

        var face = Assert.Single(Visible());
        Assert.Equal(id, face.TrackId);
        Assert.Equal(Maria, face.PersonId);
        Identify(2, Ion); // someone else may have taken the place during the stall
        Assert.Equal(Ion, Assert.Single(Visible()).PersonId);
    }

    [Fact]
    public void VeryLongStallStartsANewTrack()
    {
        See(0, 100);
        Identify(0, Maria);

        See(4, 100);

        Assert.True(Assert.Single(Visible()).IsPending);
    }

    [Fact]
    public void NamesAreDroppedAfterTwoFacesCross()
    {
        See(0, 100, 240);
        Identify(0, Maria);
        Identify(0, Ion);

        See(0.1, 125, 205);
        See(0.2, 100, 240);

        Assert.Equal(2, Visible().Count);
        Assert.All(Visible(), f => Assert.True(f.IsPending));
    }

    [Fact]
    public void NameIsDroppedWhenAnOverlappingFaceIsHidden()
    {
        See(0, 100, 240);
        Identify(0, Maria);
        Identify(0, Ion);
        See(0.1, 125, 205);

        See(0.2, 125); // the other face is now hidden behind this one
        See(1.5, 125); // and long gone

        Assert.True(Assert.Single(Visible()).IsPending);
    }

    [Fact]
    public void ResultRequestedBeforeACrossingIsIgnored()
    {
        See(0, 100, 240);
        var request = Next(0)!;

        See(0.1, 125, 205);

        Assert.False(_tracker.Assign(request, Maria, "Maria", 0.8, At(0.2)));
    }

    [Fact]
    public void PredictionFollowsAFastFace()
    {
        See(0, 0);
        See(0.1, 40);
        See(0.2, 80);
        var id = Visible()[0].TrackId;

        // 60 px past the last box overlaps it too little, but not the predicted one.
        See(0.4, 160);

        Assert.Equal(id, Assert.Single(Visible()).TrackId);
        Assert.True(Visible()[0].Velocity.X > 0);
    }

    [Fact]
    public void UnknownFacesAreRecheckedLessAndLessOften()
    {
        var time = 0.0;
        See(time, 100);
        Identify(time, null);

        foreach (var delay in new[] { 1.0, 2.0, 4.0, 4.0 })
        {
            for (var step = 0.5; step < delay; step += 0.5)
            {
                See(time + step, 100);
                Assert.Null(Next(time + step));
            }

            time += delay;
            See(time, 100);
            Identify(time, null);
        }
    }

    [Fact]
    public void PoorFacesWaitForABetterFrame()
    {
        See(0, 100);

        Assert.Null(_tracker.NextToIdentify(At(0), _ => false));

        Assert.True(Visible()[0].IsLowQuality);
        Assert.NotNull(Next(0));
        Assert.False(Visible()[0].IsLowQuality);
    }

    [Fact]
    public void ProfileFacesAreNotConsideredFacingTheCamera()
    {
        Assert.True(FaceQuality.IsFacingCamera([new(0, 0), new(40, 0), new(20, 20)]));
        Assert.False(FaceQuality.IsFacingCamera([new(0, 0), new(40, 0), new(42, 20)]));
    }

    [Fact]
    public void SecondFaceOfTheSamePersonIsReportedAsSimilar()
    {
        See(0, 100, 400);
        Identify(0, Maria, 0.8);
        Assert.True(_tracker.Assign(Next(0)!, Maria, "Maria", 0.6, At(0)));

        var other = Visible()[1];

        Assert.False(other.IsMatch);
        Assert.Equal("Maria", other.SimilarTo);
    }

    [Fact]
    public void FlatImageIsNotSharp()
    {
        var frame = new RawImageFrame(new byte[100 * 100 * 3], 100, 100);

        Assert.Equal(0, FaceQuality.Sharpness(frame, new FaceBox(0, 0, 100, 100)));
    }
}
