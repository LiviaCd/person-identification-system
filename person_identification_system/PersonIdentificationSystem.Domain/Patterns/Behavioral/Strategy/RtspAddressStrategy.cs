using PersonIdentificationSystem.Domain.Cameras;

namespace PersonIdentificationSystem.Domain.Patterns.Behavioral.Strategy;

public sealed class RtspAddressStrategy : UriAddressStrategy
{
    public override CameraKind Kind => CameraKind.Rtsp;

    protected override string[] Schemes { get; } = ["rtsp", "rtsps"];
}
