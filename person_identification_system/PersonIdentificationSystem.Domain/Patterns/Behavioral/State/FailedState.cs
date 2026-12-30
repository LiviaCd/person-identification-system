using PersonIdentificationSystem.Domain.Cameras;

namespace PersonIdentificationSystem.Domain.Patterns.Behavioral.State;

public sealed class FailedState : CameraState
{
    public override CameraStatus Status => CameraStatus.Failed;

    /// <summary>Try again.</summary>
    public override ICameraState BeginConnect() => CameraStates.Connecting;

    public override ICameraState Disconnect() => CameraStates.Offline;
}
