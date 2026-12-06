namespace PersonIdentificationDashboard.Application.Common.Exceptions;

/// <summary>Raised when a submitted photo contains no detectable face.</summary>
public sealed class FaceNotDetectedException : Exception
{
    public FaceNotDetectedException() : base("No face could be detected in the submitted image.")
    {
    }
}
