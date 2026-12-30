using PersonIdentificationSystem.Domain.Cameras;
using PersonIdentificationSystem.Domain.Exceptions;

namespace PersonIdentificationSystem.Domain.Patterns.Behavioral.Strategy;

/// <summary>A recorded video, played as if a camera filmed it.</summary>
public sealed class VideoFileAddressStrategy : ICameraAddressStrategy
{
    private static readonly string[] Extensions = [".mp4", ".avi", ".mkv", ".mov", ".webm"];

    public CameraKind Kind => CameraKind.VideoFile;

    public string Normalize(string address)
    {
        var path = address.Trim();
        if (path.Any(char.IsControl) || !Extensions.Contains(Path.GetExtension(path).ToLowerInvariant()))
        {
            throw new DomainException($"The address must be the path of a video file ({string.Join(", ", Extensions)}).");
        }

        return path;
    }

    // Both separators, because the path may come from Windows and be read on Linux.
    public string Label(string address) => address[(address.LastIndexOfAny(['/', '\\']) + 1)..];
}
