using PersonIdentificationSystem.Contracts.Vision;

namespace PersonIdentificationSystem.Vision.Cameras;

/// <summary>The cameras the Dashboard told Vision about. Kept in memory: the Dashboard sends them again after a restart.</summary>
public interface ICameraRegistry
{
    CameraRegistration? Find(Guid cameraId);

    IReadOnlyList<CameraRegistration> All();

    /// <summary>Adds or replaces a camera and returns the one it replaced, if any.</summary>
    CameraRegistration? Set(CameraRegistration camera);

    /// <summary>Returns the camera that was removed, or null if there was none.</summary>
    CameraRegistration? Remove(Guid cameraId);

    /// <summary>Makes the registry hold exactly these cameras and returns what it held before.</summary>
    IReadOnlyList<CameraRegistration> Replace(IEnumerable<CameraRegistration> cameras);
}
