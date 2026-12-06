namespace PersonIdentificationDashboard.Domain.Faces;

public readonly record struct FaceMatchResult(Guid? PersonId, double Confidence)
{
    public bool IsMatch => PersonId is not null;
}

/// <summary>
/// Domain service that decides which enrolled face template (if any) best matches
/// a probe embedding. The match threshold is a domain policy, not an infrastructure
/// concern, because it defines what "the same person" means for this system.
/// </summary>
public static class FaceMatcher
{
    /// <summary>
    /// Cosine similarity threshold above which two embeddings are considered the same face.
    /// Calibrated for the ArcFace (LResNet100E-IR) model used by the current face recognition
    /// infrastructure: scores at or above ~0.42 indicate the same person, 0.28-0.42 is
    /// ambiguous, and below 0.28 indicates different people. Re-tune if the embedding model
    /// in use changes.
    /// </summary>
    public const double DefaultMatchThreshold = 0.42;

    public static FaceMatchResult FindBestMatch(
        FaceEmbedding probe,
        IEnumerable<FaceTemplate> candidates,
        double matchThreshold = DefaultMatchThreshold)
    {
        Guid? bestPersonId = null;
        var bestScore = double.NegativeInfinity;

        foreach (var candidate in candidates)
        {
            var score = probe.CosineSimilarityTo(candidate.ToFaceEmbedding());
            if (score > bestScore)
            {
                bestScore = score;
                bestPersonId = candidate.PersonId;
            }
        }

        if (bestPersonId is null || bestScore < matchThreshold)
        {
            return new FaceMatchResult(null, double.IsFinite(bestScore) ? bestScore : 0d);
        }

        return new FaceMatchResult(bestPersonId, bestScore);
    }
}
