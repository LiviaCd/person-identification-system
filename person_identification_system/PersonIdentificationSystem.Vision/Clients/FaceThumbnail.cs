using System.Runtime.InteropServices;
using OpenCvSharp;

namespace PersonIdentificationSystem.Vision.Clients;

/// <summary>A small JPEG of one face, for a person who could not be named.</summary>
public static class FaceThumbnail
{
    private const int MaxSide = 256;
    private const int Quality = 85;

    // Room on each side, as a share of the face.
    private const float Margin = 0.3f;

    public static byte[] From(RawImageFrame frame, DetectedFace face)
    {
        var box = face.Box;
        var room = Math.Max(box.Width, box.Height) * Margin;
        var left = Math.Clamp((int)(box.X - room), 0, frame.Width - 1);
        var top = Math.Clamp((int)(box.Y - room), 0, frame.Height - 1);
        var width = Math.Clamp((int)MathF.Ceiling(box.X + box.Width + room) - left, 1, frame.Width - left);
        var height = Math.Clamp((int)MathF.Ceiling(box.Y + box.Height + room) - top, 1, frame.Height - top);

        using var rgb = new Mat(height, width, MatType.CV_8UC3);
        for (var row = 0; row < height; row++)
        {
            Marshal.Copy(frame.PixelData, ((top + row) * frame.Width + left) * 3, rgb.Ptr(row), width * 3);
        }

        using var bgr = new Mat();
        Cv2.CvtColor(rgb, bgr, ColorConversionCodes.RGB2BGR);

        var scale = (double)MaxSide / Math.Max(width, height);
        if (scale < 1)
        {
            Cv2.Resize(bgr, bgr, new Size(), scale, scale, InterpolationFlags.Area);
        }

        Cv2.ImEncode(".jpg", bgr, out var jpeg, new ImageEncodingParam(ImwriteFlags.JpegQuality, Quality));
        return jpeg;
    }
}
