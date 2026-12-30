using PersonIdentificationSystem.Domain.Cameras;

namespace PersonIdentificationSystem.Domain.Patterns.Behavioral.State;

public sealed class ConnectingState : CameraState
{
    public override CameraStatus Status => CameraStatus.Connecting;

    public override ICameraState MarkConnected() => CameraStates.Online;

    public override ICameraState MarkFailed() => CameraStates.Failed;

    public override ICameraState Disconnect() => CameraStates.Offline;
}
