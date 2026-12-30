using PersonIdentificationSystem.Domain.Cameras;

namespace PersonIdentificationSystem.Domain.Patterns.Behavioral.Strategy;

/// <summary>Picks the strategy of a camera kind.</summary>
public static class CameraAddressStrategies
{
    private static readonly Dictionary<CameraKind, ICameraAddressStrategy> Strategies = new ICameraAddressStrategy[]
    {
        new WebcamAddressStrategy(),
        new RtspAddressStrategy(),
        new HttpStreamAddressStrategy(),
        new VideoFileAddressStrategy(),
    }.ToDictionary(s => s.Kind);

    public static ICameraAddressStrategy For(CameraKind kind) =>
        Strategies.TryGetValue(kind, out var strategy)
            ? strategy
            : throw new ArgumentOutOfRangeException(nameof(kind), kind, null);
}
