using PersonIdentificationDashboard.Application.Common.Interfaces;

namespace PersonIdentificationDashboard.Application.Identification;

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
/// Each session uses its own instance. Thread-safe, because detection and identification run
/// concurrently.
/// </summary>
public sealed class FaceTracker
{
    private const double MinMatchOverlap = 0.3;
    private const double CrossingOverlap = 0.05;
    private const float VelocitySmoothing = 0.5f;

    private static readonly TimeSpan BriefGap = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan KeepLostTrack = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan MaxPrediction = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan RecheckKnown = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan[] RecheckUnknown =
        [TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(4)];

    private readonly Lock _gate = new();
    private readonly List<Track> _tracks = [];
    private int _lastId;

    /// <summary>Matches the faces of a frame captured at <paramref name="now"/> to the tracks.</summary>
    public void Update(IReadOnlyList<DetectedFace> faces, DateTimeOffset now)
    {
        lock (_gate)
        {
            _tracks.RemoveAll(t => now - t.LastSeenAt > KeepLostTrack);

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
                _tracks.Add(new Track(++_lastId, face, now));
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
                    return new IdentificationRequest(track, track.Face, track.Generation, track.BriefGaps);
                }
            }

            return null;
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

    private static void Move(Track track, DetectedFace face, DateTimeOffset now)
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

        track.Face = face;
        track.LastSeenAt = now;
        track.IsVisible = true;
    }

    private void DetectCrossings()
    {
        // Recently lost tracks count too: in a crossing the detector often loses the face behind.
        foreach (var track in _tracks.Where(t => t.IsVisible))
        {
            var crossing = _tracks.Any(o => o != track && Overlap(o.Face.Box, track.Face.Box) > CrossingOverlap);

            if (crossing && !track.IsCrossing)
            {
                Recheck(track);
            }
            else if (!crossing && track.IsCrossing)
            {
                // The two may have swapped places: drop the name until it is verified again.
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
    }
}
