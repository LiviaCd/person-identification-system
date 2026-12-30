using PersonIdentificationSystem.Domain.Cameras;

namespace PersonIdentificationSystem.Domain.Patterns.Behavioral.Strategy;

public sealed class HttpStreamAddressStrategy : UriAddressStrategy
{
    public override CameraKind Kind => CameraKind.HttpStream;

    protected override string[] Schemes { get; } = ["http", "https"];
}
