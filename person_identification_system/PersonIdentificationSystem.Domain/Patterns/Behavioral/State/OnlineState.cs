using PersonIdentificationSystem.Domain.Cameras;

namespace PersonIdentificationSystem.Domain.Patterns.Behavioral.State;

public sealed class OnlineState : CameraState
{
    public override CameraStatus Status => CameraStatus.Online;

    /// <summary>A new check of a camera that worked.</summary>
    public override ICameraState BeginConnect() => CameraStates.Connecting;

    /// <summary>The connection was lost.</summary>
    public override ICameraState MarkFailed() => CameraStates.Failed;

    public override ICameraState Disconnect() => CameraStates.Offline;
}
