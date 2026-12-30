using PersonIdentificationSystem.Domain.Cameras;

namespace PersonIdentificationSystem.Domain.Patterns.Behavioral.State;

public sealed class OfflineState : CameraState
{
    public override CameraStatus Status => CameraStatus.Offline;

    public override ICameraState BeginConnect() => CameraStates.Connecting;

    public override ICameraState Disconnect() => this;
}
