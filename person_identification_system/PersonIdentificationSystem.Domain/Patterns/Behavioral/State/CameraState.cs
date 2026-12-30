using PersonIdentificationSystem.Domain.Cameras;
using PersonIdentificationSystem.Domain.Exceptions;

namespace PersonIdentificationSystem.Domain.Patterns.Behavioral.State;

/// <summary>Every action is refused unless a state says otherwise.</summary>
public abstract class CameraState : ICameraState
{
    public abstract CameraStatus Status { get; }

    public virtual ICameraState BeginConnect() => Refuse("start connecting");

    public virtual ICameraState MarkConnected() => Refuse("be marked connected");

    public virtual ICameraState MarkFailed() => Refuse("be marked failed");

    public virtual ICameraState Disconnect() => Refuse("be disconnected");

    private ICameraState Refuse(string action) =>
        throw new DomainException($"A camera that is {Status.ToString().ToLowerInvariant()} cannot {action}.");
}
