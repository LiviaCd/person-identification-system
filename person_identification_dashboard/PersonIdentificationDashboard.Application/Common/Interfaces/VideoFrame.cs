namespace PersonIdentificationDashboard.Application.Common.Interfaces;

/// <summary>
/// One captured video frame in two representations: JPEG bytes for serving a live preview
/// over HTTP, and already-decoded raw pixels for feeding face recognition directly, without
/// re-decoding the JPEG.
/// </summary>
public sealed record VideoFrame(byte[] JpegBytes, RawImageFrame Raw);
