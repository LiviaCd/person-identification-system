namespace PersonIdentificationDashboard.Application.Common.Interfaces;

/// <summary>
/// A single already-decoded image, as interleaved 24-bit RGB pixel bytes (3 bytes per pixel,
/// row-major, no row padding -- <c>PixelData.Length == Width * Height * 3</c>).
/// </summary>
public sealed record RawImageFrame(byte[] PixelData, int Width, int Height);
