namespace PersonIdentificationDashboard.Domain.Faces;

/// <summary>
/// A normalized face embedding vector produced by a face recognition model.
/// Equality and similarity are defined by cosine similarity between vectors,
/// not by exact value comparison, since models output floating point data.
/// </summary>
public sealed class FaceEmbedding
{
    public const int ExpectedDimensions = 512;

    public ReadOnlyMemory<float> Vector { get; }

    private FaceEmbedding(float[] vector)
    {
        Vector = vector;
    }

    public static FaceEmbedding Create(float[] vector)
    {
        if (vector.Length == 0)
        {
            throw new ArgumentException("Face embedding vector cannot be empty.", nameof(vector));
        }

        return new FaceEmbedding(Normalize(vector));
    }

    /// <summary>
    /// Cosine similarity between two L2-normalized vectors, equivalent to their dot product.
    /// Range is [-1, 1]; values near 1 mean the same face.
    /// </summary>
    public double CosineSimilarityTo(FaceEmbedding other)
    {
        var a = Vector.Span;
        var b = other.Vector.Span;

        if (a.Length != b.Length)
        {
            throw new InvalidOperationException(
                $"Cannot compare embeddings of different dimensions ({a.Length} vs {b.Length}).");
        }

        double dot = 0;
        for (var i = 0; i < a.Length; i++)
        {
            dot += a[i] * b[i];
        }

        return dot;
    }

    private static float[] Normalize(float[] vector)
    {
        double sumOfSquares = 0;
        foreach (var value in vector)
        {
            sumOfSquares += value * value;
        }

        var magnitude = Math.Sqrt(sumOfSquares);
        if (magnitude == 0)
        {
            throw new ArgumentException("Face embedding vector cannot be all zeros.", nameof(vector));
        }

        var normalized = new float[vector.Length];
        for (var i = 0; i < vector.Length; i++)
        {
            normalized[i] = (float)(vector[i] / magnitude);
        }

        return normalized;
    }

    public float[] ToArray() => Vector.ToArray();
}
