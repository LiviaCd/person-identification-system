namespace PersonIdentificationSystem.Domain.Exceptions;

public sealed class CameraNotFoundException : DomainException
{
    public CameraNotFoundException(Guid cameraId) : base($"Camera '{cameraId}' was not found.")
    {
    }
}
