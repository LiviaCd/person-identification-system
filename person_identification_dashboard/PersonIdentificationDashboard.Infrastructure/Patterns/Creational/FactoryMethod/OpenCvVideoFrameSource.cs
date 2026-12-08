using System.Runtime.InteropServices;
using OpenCvSharp;
using PersonIdentificationDashboard.Application.Common.Interfaces;

namespace PersonIdentificationDashboard.Infrastructure.Patterns.Creational.FactoryMethod;

/// <summary>
/// Reads frames from a webcam, RTSP/HTTP stream, or video file via OpenCvSharp. Each frame is
/// produced both as JPEG bytes (for serving a live preview over HTTP) and as raw RGB24 pixels
/// (so face recognition can run directly on it without re-decoding the JPEG).
/// </summary>
public abstract class OpenCvVideoFrameSource : IVideoFrameSource
{
    private const int PreviewJpegQuality = 70;

    private readonly VideoCapture _capture;

    protected OpenCvVideoFrameSource(VideoCapture capture) => _capture = capture;

    public bool IsOpened => _capture.IsOpened();

    /// <summary>Null for live sources, where reading already blocks until the next frame.</summary>
    public virtual TimeSpan? FrameInterval => null;

    public bool TryReadFrame(out VideoFrame frame)
    {
        using var mat = new Mat();
        if (!_capture.Read(mat) || mat.Empty())
        {
            frame = null!;
            return false;
        }

        Cv2.ImEncode(".jpg", mat, out var jpegBytes, new ImageEncodingParam(ImwriteFlags.JpegQuality, PreviewJpegQuality));

        // OpenCV decodes frames as BGR; ImageSharp's Rgb24 (used downstream by FaceAiSharp)
        // expects RGB, so the channel order has to be swapped before the raw copy below.
        using var rgbMat = new Mat();
        Cv2.CvtColor(mat, rgbMat, ColorConversionCodes.BGR2RGB);

        // A row-major, unpadded copy is required for Image.LoadPixelData to interpret the
        // buffer correctly; CvtColor's output into a fresh Mat is always continuous, but this
        // guards against that assumption ever becoming false for some future input format.
        using var continuousRgbMat = rgbMat.IsContinuous() ? rgbMat : rgbMat.Clone();

        var pixelData = new byte[continuousRgbMat.Width * continuousRgbMat.Height * 3];
        Marshal.Copy(continuousRgbMat.Data, pixelData, 0, pixelData.Length);

        frame = new VideoFrame(jpegBytes, new RawImageFrame(pixelData, continuousRgbMat.Width, continuousRgbMat.Height));
        return true;
    }

    public void Dispose() => _capture.Dispose();
}
