using PersonIdentificationSystem.Application.Cameras;
using PersonIdentificationSystem.Domain.Cameras;

namespace PersonIdentificationSystem.Infrastructure.Patterns.Structural.Adapter;

/// <summary>Adapter: makes the file system answer "can this video be reached?" by looking for the file.</summary>
public sealed class FileCameraProbe : ICameraProbe
{
    public CameraKind Kind => CameraKind.VideoFile;

    public Task<CameraProbeResult> CheckAsync(string address, CancellationToken cancellationToken) =>
        Task.FromResult(File.Exists(address)
            ? new CameraProbeResult(true)
            : new CameraProbeResult(false, "The video file does not exist on the server."));
}
