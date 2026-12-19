using PersonIdentificationDashboard.Contracts.Recognition;

namespace PersonIdentificationDashboard.Infrastructure.Recognition;

/// <summary>Cuts out the part of a frame around one face, so that a whole frame is not sent for each.</summary>
public static class FaceCrop
{
    // Room on each side, as a share of the face: alignment rotates and scales around the landmarks.
    private const float Margin = 0.75f;

    public static IdentifyFaceRequest Around(RawImageFrame frame, DetectedFace face)
    {
        var box = face.Box;
        var room = Math.Max(box.Width, box.Height) * Margin;
        var left = Math.Clamp((int)(box.X - room), 0, frame.Width - 1);
        var top = Math.Clamp((int)(box.Y - room), 0, frame.Height - 1);
        var width = Math.Clamp((int)MathF.Ceiling(box.X + box.Width + room) - left, 1, frame.Width - left);
        var height = Math.Clamp((int)MathF.Ceiling(box.Y + box.Height + room) - top, 1, frame.Height - top);

        var pixels = new byte[width * height * 3];
        for (var row = 0; row < height; row++)
        {
            Array.Copy(frame.PixelData, ((top + row) * frame.Width + left) * 3, pixels, row * width * 3, width * 3);
        }

        return new IdentifyFaceRequest(
            new RawImageFrame(pixels, width, height),
            new DetectedFace(
                new FaceBox(box.X - left, box.Y - top, box.Width, box.Height),
                face.Landmarks.Select(p => new FacePoint(p.X - left, p.Y - top)).ToArray()));
    }
}
