using PersonIdentificationSystem.Domain.Cameras;

namespace PersonIdentificationSystem.Domain.Patterns.Behavioral.State;

/// <summary>The states hold no data, so one instance of each is shared.</summary>
public static class CameraStates
{
    public static readonly ICameraState Offline = new OfflineState();
    public static readonly ICameraState Connecting = new ConnectingState();
    public static readonly ICameraState Online = new OnlineState();
    public static readonly ICameraState Failed = new FailedState();

    public static ICameraState For(CameraStatus status) => status switch
    {
        CameraStatus.Offline => Offline,
        CameraStatus.Connecting => Connecting,
        CameraStatus.Online => Online,
        CameraStatus.Failed => Failed,
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, null),
    };
}
