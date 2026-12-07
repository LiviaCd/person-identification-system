using PersonIdentificationDashboard.Application.Common.Interfaces;

namespace PersonIdentificationDashboard.Application.Identification;

/// <summary>
/// Rejects faces too small, too blurred or too turned away to give a reliable embedding. The
/// thresholds are deliberately lenient: tune them against the camera in use.
/// </summary>
public static class FaceQuality
{
    private const float MinSize = 48;
    private const double MinSharpness = 20;
    private const float MaxNoseOffset = 0.4f;
    private const int SampleSize = 64;

    public static bool IsGoodEnough(RawImageFrame frame, DetectedFace face) =>
        Math.Min(face.Box.Width, face.Box.Height) >= MinSize
        && IsFacingCamera(face.Landmarks)
        && Sharpness(frame, face.Box) >= MinSharpness;

    /// <summary>
    /// Landmarks are two eyes, nose tip, two mouth corners. On a frontal face the nose sits midway
    /// between the eyes; in profile it moves towards or past one of them.
    /// </summary>
    public static bool IsFacingCamera(IReadOnlyList<FacePoint> landmarks)
    {
        if (landmarks.Count < 3)
        {
            return true;
        }

        var (first, second, nose) = (landmarks[0], landmarks[1], landmarks[2]);
        var (dx, dy) = (second.X - first.X, second.Y - first.Y);
        var lengthSquared = dx * dx + dy * dy;
        if (lengthSquared == 0)
        {
            return false;
        }

        // Position of the nose along the line between the eyes (0 and 1 are the eyes).
        var position = ((nose.X - first.X) * dx + (nose.Y - first.Y) * dy) / lengthSquared;
        return Math.Abs(position - 0.5f) <= MaxNoseOffset;
    }

    /// <summary>Variance of the Laplacian over the face, sampled to a fixed size. Higher is sharper.</summary>
    public static double Sharpness(RawImageFrame frame, FaceBox box)
    {
        var gray = new double[SampleSize, SampleSize];
        for (var row = 0; row < SampleSize; row++)
        {
            var y = Math.Clamp((int)(box.Y + (row + 0.5f) * box.Height / SampleSize), 0, frame.Height - 1);
            for (var column = 0; column < SampleSize; column++)
            {
                var x = Math.Clamp((int)(box.X + (column + 0.5f) * box.Width / SampleSize), 0, frame.Width - 1);
                var i = (y * frame.Width + x) * 3;
                gray[row, column] = 0.299 * frame.PixelData[i] + 0.587 * frame.PixelData[i + 1] + 0.114 * frame.PixelData[i + 2];
            }
        }

        double sum = 0, sumOfSquares = 0;
        for (var row = 1; row < SampleSize - 1; row++)
        {
            for (var column = 1; column < SampleSize - 1; column++)
            {
                var value = gray[row - 1, column] + gray[row + 1, column] + gray[row, column - 1]
                    + gray[row, column + 1] - 4 * gray[row, column];
                sum += value;
                sumOfSquares += value * value;
            }
        }

        const int count = (SampleSize - 2) * (SampleSize - 2);
        var mean = sum / count;
        return sumOfSquares / count - mean * mean;
    }
}
