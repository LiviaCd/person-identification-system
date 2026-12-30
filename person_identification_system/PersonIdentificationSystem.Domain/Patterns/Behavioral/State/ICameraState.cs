using PersonIdentificationSystem.Domain.Cameras;

namespace PersonIdentificationSystem.Domain.Patterns.Behavioral.State;

/// <summary>
/// State: what a camera may do depends on its connection status. Each method returns the state the
/// camera moves to, or throws when the action makes no sense in the current one.
/// </summary>
public interface ICameraState
{
    CameraStatus Status { get; }

    ICameraState BeginConnect();

    ICameraState MarkConnected();

    ICameraState MarkFailed();

    ICameraState Disconnect();
}
