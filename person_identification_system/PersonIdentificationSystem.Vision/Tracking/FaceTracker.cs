using Microsoft.Extensions.Logging;

namespace PersonIdentificationSystem.Vision.Tracking;

/// <summary>
/// Follows faces from one video frame to the next, so that the expensive identification runs only
/// for new faces and for re-checks.
///
/// A track is matched to the detection that best overlaps its predicted position. Its name comes
/// from the first identification and then changes only when two results in a row agree on someone
/// else. Whenever the track may have passed to another person (two faces crossed, or it vanished
/// for a moment) it is re-checked at once. After a crossing or a longer absence, a result still
/// being computed is discarded; after a brief one it is kept, and a fresh check follows.
///
/// A stall in processing is not an absence: a face that was in the previous frame keeps its track
/// and name across it, up to a limit, and is re-checked.
///
/// Each session uses its own instance. Thread-safe, because detection and identification run
/// concurrently.
/// </summary>
public sealed class FaceTracker(ILogger? logger = null)
{
    private const double MinMatchOverlap = 0.3;
    private const double CrossingOverlap = 0.05;
    private const float VelocitySmoothing = 0.5f;

    private static readonly TimeSpan BriefGap = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan KeepLostTrack = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan MaxStall = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan MaxPrediction = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan RecheckKnown = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan[] RecheckUnknown =
        [TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(4)];

    private readonly Lock _gate = new();
    private readonly List<Track> _tracks = [];
    private int _lastId;
    private DateTimeOffset? _lastFrameAt;

    /// <summary>Matches the faces of a frame captured at <paramref name="now"/> to the tracks.</summary>
    public void Update(IReadOnlyList<DetectedFace> faces, DateTimeOffset now)
    {
        lock (_gate)
        {
            if (now - _lastFrameAt is { } frameGap && frameGap > BriefGap)
            {
                logger?.LogInformation(
                    "Tracker: {GapMs:F0} ms between processed frames", frameGap.TotalMilliseconds);
            }

            _lastFrameAt = now;

            _tracks.RemoveAll(t =>
            {
                var unseen = now - t.LastSeenAt;
                // A track still visible was not missed by any frame: only time has passed.
                if (unseen <= (t.IsVisible ? MaxStall : KeepLostTrack))
                {
                    return false;
                }

                logger?.LogInformation(
                    "Tracker: track {TrackId} removed, not seen for {GapMs:F0} ms (identified: {IsIdentified})",
                    t.Id, unseen.TotalMilliseconds, t.IsIdentified);
                return true;
            });

            var pairs =
                from track in _tracks
                let predicted = Predict(track, now)
                from face in faces
                let overlap = Overlap(predicted, face.Box)
                where overlap >= MinMatchOverlap
                orderby overlap descending
                select (track, face);

            var seen = new HashSet<Track>();
            var used = new HashSet<DetectedFace>(ReferenceEqualityComparer.Instance);
            foreach (var (track, face) in pairs.ToList())
            {
                if (!seen.Contains(track) && !used.Contains(face))
                {
                    seen.Add(track);
                    used.Add(face);
                    Move(track, face, now);
                }
            }

            foreach (var track in _tracks.Where(t => !seen.Contains(t)))
            {
                track.IsVisible = false;
            }

            foreach (var face in faces.Where(f => !used.Contains(f)))
            {
                // The best overlap tells a face that jumped away from its track from a truly new one.
                var bestOverlap = _tracks.Select(t => Overlap(Predict(t, now), face.Box)).DefaultIfEmpty().Max();
                _tracks.Add(new Track(++_lastId, face, now));
                logger?.LogInformation(
                    "Tracker: track {TrackId} created, best overlap with existing tracks {Overlap:F2}, face {Width:F0}x{Height:F0}",
                    _lastId, bestOverlap, face.Box.Width, face.Box.Height);
            }

            DetectCrossings();
        }
    }

    /// <summary>
    /// The visible face most in need of identification: new ones first, then the most overdue.
    /// Faces rejected by <paramref name="isGoodEnough"/> wait for a better frame.
    /// </summary>
    public IdentificationRequest? NextToIdentify(DateTimeOffset now, Func<DetectedFace, bool> isGoodEnough)
    {
        lock (_gate)
        {
            var due = _tracks
                .Where(t => t.IsVisible && t.DueAt <= now)
                .OrderBy(t => t.IsIdentified)
                .ThenBy(t => t.DueAt);

            foreach (var track in due)
            {
                track.IsLowQuality = !isGoodEnough(track.Face);
                if (!track.IsLowQuality)
                {
                    track.HiddenSince = null;
                    return new IdentificationRequest(track, track.Face, track.Generation, track.BriefGaps);
                }

                track.HiddenSince ??= now;
            }

            return null;
        }
    }

    /// <summary>
    /// The faces that have been in view, for at least <paramref name="after"/>, without ever being good enough
    /// to identify. Each track is given once.
    /// </summary>
    public IReadOnlyList<DetectedFace> TakeHidden(DateTimeOffset now, TimeSpan after)
    {
        lock (_gate)
        {
            var hidden = _tracks
                .Where(t => t.IsVisible && !t.HiddenReported && t.PersonId is null && now - t.HiddenSince >= after)
                .ToList();
            hidden.ForEach(t => t.HiddenReported = true);
            return hidden.Select(t => t.Face).ToList();
        }
    }

    /// <summary>
    /// Whether nobody was recognized twice in a row. One such result may be a passing bad frame.
    /// </summary>
    public bool IsConfirmedUnknown(Track track)
    {
        lock (_gate)
        {
            return track is { IsIdentified: true, PersonId: null, UnknownStreak: > 0 };
        }
    }

    /// <summary>
    /// Applies one identification result. A person already held by another visible face with at
    /// least this confidence counts as no match. Returns false if the result is stale, because the
    /// track may have changed hands since the request was made.
    /// </summary>
    public bool Assign(IdentificationRequest request, Guid? personId, string? fullName, double confidence, DateTimeOffset now)
    {
        lock (_gate)
        {
            var track = request.Track;
            if (track.Generation != request.Generation)
            {
                return false;
            }

            string? similarTo = null;
            if (personId is not null && _tracks.Any(t =>
                    t != track && t.IsVisible && t.PersonId == personId && t.Confidence >= confidence))
            {
                similarTo = fullName;
                personId = null;
                fullName = null;
            }

            track.SimilarTo = similarTo;

            var agrees = track.IsIdentified && personId == track.PersonId;
            var confirmed = track.HasChallenger && personId == track.ChallengerId;

            // The face was briefly lost after this result was requested.
            var predatesGap = track.BriefGaps != request.BriefGaps;

            if (!track.IsIdentified || (track.TrustNextResult && !predatesGap) || agrees || confirmed)
            {
                track.UnknownStreak = personId is null && agrees ? track.UnknownStreak + 1 : 0;
                track.PersonId = personId;
                track.FullName = fullName;
                track.Confidence = confidence;
                track.IsIdentified = true;
                track.TrustNextResult = false;
                track.HasChallenger = false;
                track.DueAt = now + (personId is null
                    ? RecheckUnknown[Math.Min(track.UnknownStreak, RecheckUnknown.Length - 1)]
                    : RecheckKnown);
            }
            else
            {
                logger?.LogInformation(
                    "Tracker: track {TrackId} got a different result (match: {IsMatch}, confidence {Confidence:F3}), checking again",
                    track.Id, personId is not null, confidence);

                // One different result could be a bad frame: check again right away.
                track.HasChallenger = true;
                track.ChallengerId = personId;
                track.DueAt = now;
            }

            if (predatesGap)
            {
                // Show the result, but verify it against what is in view now.
                track.TrustNextResult = true;
                track.DueAt = now;
            }

            return true;
        }
    }

    /// <summary>The faces seen in the latest frame, from left to right.</summary>
    public IReadOnlyList<TrackedFaceDto> Visible(int frameWidth, int frameHeight)
    {
        lock (_gate)
        {
            // A person can be only one face: the most confident track keeps the name.
            var claimed = new HashSet<Guid>();
            return _tracks
                .Where(t => t.IsVisible)
                .OrderByDescending(t => t.Confidence)
                .Select(t =>
                {
                    var isMatch = t.PersonId is { } id && claimed.Add(id);
                    var similarTo = isMatch ? null : t.PersonId is not null ? t.FullName : t.SimilarTo;
                    var box = t.Face.Box;
                    return new TrackedFaceDto(
                        t.Id,
                        !t.IsIdentified,
                        t.IsLowQuality,
                        isMatch,
                        isMatch ? t.PersonId : null,
                        isMatch ? t.FullName : null,
                        t.Confidence,
                        new FaceBox(box.X / frameWidth, box.Y / frameHeight, box.Width / frameWidth, box.Height / frameHeight),
                        new FacePoint(t.VelocityX / frameWidth, t.VelocityY / frameHeight),
                        similarTo);
                })
                .OrderBy(f => f.Box.X)
                .ToList();
        }
    }

    private static FaceBox Predict(Track track, DateTimeOffset now)
    {
        var elapsed = now - track.LastSeenAt;
        var seconds = (float)(elapsed < MaxPrediction ? elapsed : MaxPrediction).TotalSeconds;
        var box = track.Face.Box;
        return box with { X = box.X + track.VelocityX * seconds, Y = box.Y + track.VelocityY * seconds };
    }

    private void Move(Track track, DetectedFace face, DateTimeOffset now)
    {
        var seconds = (float)(now - track.LastSeenAt).TotalSeconds;
        if (seconds > 0)
        {
            var old = track.Face.Box;
            var vx = (face.Box.X + face.Box.Width / 2 - old.X - old.Width / 2) / seconds;
            var vy = (face.Box.Y + face.Box.Height / 2 - old.Y - old.Height / 2) / seconds;
            track.VelocityX += VelocitySmoothing * (vx - track.VelocityX);
            track.VelocityY += VelocitySmoothing * (vy - track.VelocityY);
        }

        // Back after a gap: keep the name on screen, but let a new result overrule it.
        if (!track.IsVisible)
        {
            logger?.LogInformation(
                "Tracker: track {TrackId} seen again after {GapMs:F0} ms", track.Id, (now - track.LastSeenAt).TotalMilliseconds);

            if (now - track.LastSeenAt < BriefGap)
            {
                // Typically a single missed detection: not worth discarding work in progress.
                track.BriefGaps++;
                track.TrustNextResult = true;
                track.DueAt = DateTimeOffset.MinValue;
            }
            else
            {
                Recheck(track);
            }
        }
        else if (now - track.LastSeenAt > KeepLostTrack)
        {
            logger?.LogInformation(
                "Tracker: track {TrackId} kept across a {GapMs:F0} ms stall, checking again",
                track.Id, (now - track.LastSeenAt).TotalMilliseconds);
            Recheck(track);
        }

        track.Face = face;
        track.LastSeenAt = now;
        track.IsVisible = true;
    }

    private void DetectCrossings()
    {
        // Recently lost tracks count too: in a crossing the detector often loses the face behind.
        foreach (var track in _tracks.Where(t => t.IsVisible))
        {
            var other = _tracks.FirstOrDefault(o => o != track && Overlap(o.Face.Box, track.Face.Box) > CrossingOverlap);
            var crossing = other is not null;

            if (crossing && !track.IsCrossing)
            {
                logger?.LogInformation(
                    "Tracker: track {TrackId} crossing track {OtherId} (overlap {Overlap:F2}, other visible: {OtherVisible})",
                    track.Id, other!.Id, Overlap(other.Face.Box, track.Face.Box), other.IsVisible);
                Recheck(track);
            }
            else if (!crossing && track.IsCrossing)
            {
                // The two may have swapped places: drop the name until it is verified again.
                logger?.LogInformation("Tracker: track {TrackId} crossing ended, name cleared", track.Id);
                Recheck(track);
                track.IsIdentified = false;
                track.PersonId = null;
                track.FullName = null;
                track.SimilarTo = null;
                track.Confidence = 0;
            }

            track.IsCrossing = crossing;
        }
    }

    private static void Recheck(Track track)
    {
        track.Generation++;
        track.TrustNextResult = true;
        track.HasChallenger = false;
        track.UnknownStreak = 0;
        track.DueAt = DateTimeOffset.MinValue;
    }

    private static double Overlap(FaceBox a, FaceBox b)
    {
        var width = Math.Min(a.X + a.Width, b.X + b.Width) - Math.Max(a.X, b.X);
        var height = Math.Min(a.Y + a.Height, b.Y + b.Height) - Math.Max(a.Y, b.Y);
        if (width <= 0 || height <= 0)
        {
            return 0;
        }

        var intersection = width * height;
        return intersection / (a.Width * a.Height + b.Width * b.Height - intersection);
    }

    /// <summary>An identification to run for a track, as it was when requested.</summary>
    public sealed record IdentificationRequest(Track Track, DetectedFace Face, int Generation, int BriefGaps);

    public sealed class Track(int id, DetectedFace face, DateTimeOffset now)
    {
        public int Id { get; } = id;

        public Guid? PersonId { get; internal set; }

        public double Confidence { get; internal set; }

        internal DetectedFace Face { get; set; } = face;

        internal DateTimeOffset LastSeenAt { get; set; } = now;

        internal DateTimeOffset DueAt { get; set; } = DateTimeOffset.MinValue;

        internal string? FullName { get; set; }

        internal float VelocityX { get; set; }

        internal float VelocityY { get; set; }

        internal bool IsVisible { get; set; } = true;

        internal bool IsIdentified { get; set; }

        internal bool IsLowQuality { get; set; }

        internal bool IsCrossing { get; set; }

        internal bool TrustNextResult { get; set; }

        internal bool HasChallenger { get; set; }

        internal Guid? ChallengerId { get; set; }

        internal int UnknownStreak { get; set; }

        internal int Generation { get; set; }

        internal int BriefGaps { get; set; }

        internal string? SimilarTo { get; set; }

        /// <summary>Since when the face has not been good enough to identify.</summary>
        internal DateTimeOffset? HiddenSince { get; set; }

        internal bool HiddenReported { get; set; }
    }
}
