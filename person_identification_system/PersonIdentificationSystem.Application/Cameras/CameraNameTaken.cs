using PersonIdentificationSystem.Domain.Exceptions;

namespace PersonIdentificationSystem.Application.Cameras;

internal static class CameraNameTaken
{
    public static DomainException Error(string name) => new($"A camera named '{name.Trim()}' already exists.");
}
