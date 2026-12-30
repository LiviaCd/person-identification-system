using PersonIdentificationSystem.Contracts.Vision;

namespace PersonIdentificationSystem.Vision.Cameras;

public sealed class CameraRegistry : ICameraRegistry
{
    private readonly object _gate = new();
    private readonly Dictionary<Guid, CameraRegistration> _cameras = [];

    public CameraRegistration? Find(Guid cameraId)
    {
        lock (_gate)
        {
            return _cameras.GetValueOrDefault(cameraId);
        }
    }

    public IReadOnlyList<CameraRegistration> All()
    {
        lock (_gate)
        {
            return _cameras.Values.ToList();
        }
    }

    public CameraRegistration? Set(CameraRegistration camera)
    {
        lock (_gate)
        {
            var previous = _cameras.GetValueOrDefault(camera.Id);
            _cameras[camera.Id] = camera;
            return previous;
        }
    }

    public CameraRegistration? Remove(Guid cameraId)
    {
        lock (_gate)
        {
            return _cameras.Remove(cameraId, out var removed) ? removed : null;
        }
    }

    public IReadOnlyList<CameraRegistration> Replace(IEnumerable<CameraRegistration> cameras)
    {
        lock (_gate)
        {
            var previous = _cameras.Values.ToList();
            _cameras.Clear();
            foreach (var camera in cameras)
            {
                _cameras[camera.Id] = camera;
            }

            return previous;
        }
    }
}
